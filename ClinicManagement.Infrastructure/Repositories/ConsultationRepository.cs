using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

// Module 5. Rule of thumb used everywhere below: first prove the consultation/visit belongs to the
// calling doctor, then change it. A doctor id from the signed-in account is passed in; it is never
// taken from the browser.
public class ConsultationRepository(ClinicDbContext db, IClinicClock clock) : IConsultationRepository
{
    private const string NotYours = "This record belongs to another doctor.";

    // ---------- start ----------

    public Task<OpResult<ConsultationDto>> StartAsync(int doctorId, int walkInId) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var visit = await db.WalkIns.Include(w => w.Consultation).FirstOrDefaultAsync(w => w.Id == walkInId);
            if (visit is null) return OpResult<ConsultationDto>.Fail(Outcome.NotFound, "Visit not found.");
            if (visit.DoctorId != doctorId) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, NotYours);

            // Pressing Start twice (or two tabs) must never create a second consultation.
            if (visit.Consultation is not null)
                return OpResult<ConsultationDto>.Ok((await LoadAsync(visit.Consultation.Id))!, "Consultation already started.");

            if (visit.Status != WalkInStatus.Called || visit.VisitDate != clock.Today)
                return OpResult<ConsultationDto>.Fail(Outcome.Conflict, "Only a patient who has been called can be started.");

            var now = clock.UtcNow;
            var consultation = new Consultation
            {
                WalkInId = visit.Id,
                Status = ConsultationStatus.Draft,
                StartedAtUtc = now,
                UpdatedAtUtc = now
            };
            visit.Status = WalkInStatus.InConsultation;   // both changes are saved together or not at all
            db.Consultations.Add(consultation);
            await db.SaveChangesAsync();
            return OpResult<ConsultationDto>.Created((await LoadAsync(consultation.Id))!, "Consultation started.");
        });

    // ---------- read ----------

    public async Task<OpResult<ConsultationDto>> GetAsync(int doctorId, int consultationId)
    {
        var dto = await LoadAsync(consultationId);
        if (dto is null) return OpResult<ConsultationDto>.Fail(Outcome.NotFound, "Consultation not found.");
        if (dto.DoctorId != doctorId) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, NotYours);
        return OpResult<ConsultationDto>.Ok(dto, "Consultation retrieved successfully.");
    }

    // History: first authorise the CURRENT encounter, then take the patient from it.
    // There is deliberately no "give me the history of patient X" endpoint.
    public async Task<OpResult<List<HistoryItemDto>>> GetHistoryAsync(int doctorId, int consultationId)
    {
        var current = await db.Consultations.AsNoTracking()
            .Where(c => c.Id == consultationId)
            .Select(c => new { c.WalkIn!.PatientId, c.WalkIn.DoctorId, c.StartedAtUtc })
            .FirstOrDefaultAsync();
        if (current is null) return OpResult<List<HistoryItemDto>>.Fail(Outcome.NotFound, "Consultation not found.");
        if (current.DoctorId != doctorId) return OpResult<List<HistoryItemDto>>.Fail(Outcome.Forbidden, NotYours);

        // Completed visits only, newest first. Unfinished drafts are never history.
        var items = await (from c in db.Consultations.AsNoTracking()
                           where c.WalkIn!.PatientId == current.PatientId
                                 && c.Status == ConsultationStatus.Completed
                                 && c.CompletedAtUtc <= current.StartedAtUtc && c.Id != consultationId
                           orderby c.CompletedAtUtc descending
                           select new HistoryItemDto
                           {
                               ConsultationId = c.Id,
                               VisitDate = c.WalkIn!.VisitDate,
                               DoctorName = db.Users.Where(u => u.Id == c.WalkIn.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
                               Complaint = c.Complaint,
                               Findings = c.Findings,
                               Diagnosis = c.Diagnosis,
                               Notes = c.Notes
                           }).ToListAsync();

        if (items.Count > 0)
        {
            var ids = items.Select(i => i.ConsultationId).ToList();
            var medicines = await db.Prescriptions.AsNoTracking()
                .Where(p => ids.Contains(p.ConsultationId))
                .OrderBy(p => p.SortOrder)
                .Select(p => new { p.ConsultationId, Dto = new MedicineDto { MedicineName = p.MedicineName, Dose = p.Dose, Frequency = p.Frequency, Duration = p.Duration, Instructions = p.Instructions } })
                .ToListAsync();
            var byVisit = medicines.ToLookup(m => m.ConsultationId, m => m.Dto);
            foreach (var item in items)
                item.Medicines = byVisit[item.ConsultationId].ToList();
        }
        return OpResult<List<HistoryItemDto>>.Ok(items, "History retrieved successfully.");
    }

    // ---------- save draft ----------

    public Task<OpResult<ConsultationDto>> SaveDraftAsync(int doctorId, int consultationId, ConsultationSaveDto input) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var c = await db.Consultations.Include(x => x.WalkIn).Include(x => x.Prescriptions)
                .FirstOrDefaultAsync(x => x.Id == consultationId);
            if (c is null) return OpResult<ConsultationDto>.Fail(Outcome.NotFound, "Consultation not found.");
            if (c.WalkIn!.DoctorId != doctorId) return OpResult<ConsultationDto>.Fail(Outcome.Forbidden, NotYours);
            if (c.Status != ConsultationStatus.Draft)
                return OpResult<ConsultationDto>.Fail(Outcome.Conflict, "A completed consultation is read-only.");

            if (input.Medicines.Any(m => m is null))
                return OpResult<ConsultationDto>.Fail(Outcome.BadRequest, "Remove empty medicine entries.");

            // If the screen is older than the saved record, EF throws on SaveChanges and we answer 409.
            db.Entry(c).Property(x => x.RowVersion).OriginalValue = input.RowVersion;

            c.Complaint = Clean(input.Complaint);
            c.Findings = Clean(input.Findings);
            c.Diagnosis = Clean(input.Diagnosis);
            c.Notes = Clean(input.Notes);
            c.UpdatedAtUtc = clock.UtcNow;   // always changes, so the parent row version moves even if only medicines changed

            // Replace this consultation's medicine lines (and only this consultation's).
            db.Prescriptions.RemoveRange(c.Prescriptions);
            var order = 0;
            foreach (var m in input.Medicines)
            {
                db.Prescriptions.Add(new Prescription
                {
                    ConsultationId = c.Id,
                    MedicineName = m.MedicineName.Trim(),
                    Dose = m.Dose.Trim(),
                    Frequency = m.Frequency.Trim(),
                    Duration = m.Duration.Trim(),
                    Instructions = Clean(m.Instructions),
                    SortOrder = ++order
                });
            }
            await db.SaveChangesAsync();
            return OpResult<ConsultationDto>.Ok((await LoadAsync(c.Id))!, "Draft saved.");
        });

    // ---------- complete ----------

    // One transaction: consultation -> Completed, visit -> Completed, invoice created.
    // If any step fails, none of them happens.
    public Task<OpResult<CompleteResultDto>> CompleteAsync(int doctorId, int consultationId, byte[] rowVersion) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var c = await db.Consultations.Include(x => x.WalkIn).FirstOrDefaultAsync(x => x.Id == consultationId);
            if (c is null) return OpResult<CompleteResultDto>.Fail(Outcome.NotFound, "Consultation not found.");
            if (c.WalkIn!.DoctorId != doctorId) return OpResult<CompleteResultDto>.Fail(Outcome.Forbidden, NotYours);

            // Completing twice just returns the first result. No second invoice.
            if (c.Status == ConsultationStatus.Completed)
            {
                var existing = await db.Invoices.AsNoTracking().FirstAsync(i => i.ConsultationId == c.Id);
                return OpResult<CompleteResultDto>.Ok(ToResult(c.Id, existing), "Consultation was already completed.");
            }

            if (!c.RowVersion.SequenceEqual(rowVersion))
                return OpResult<CompleteResultDto>.Fail(Outcome.Conflict, "The draft changed. Reload and review it before completing.");

            if (c.WalkIn.Status != WalkInStatus.InConsultation)
                return OpResult<CompleteResultDto>.Fail(Outcome.Conflict, "This visit is not in consultation.");
            if (string.IsNullOrWhiteSpace(c.Complaint) || string.IsNullOrWhiteSpace(c.Diagnosis))
                return OpResult<CompleteResultDto>.Fail(Outcome.BadRequest, "Save a complaint and a diagnosis before completing.");

            var fee = await db.Doctors.AsNoTracking().Where(d => d.Id == doctorId).Select(d => d.ConsultationFee).FirstAsync();
            var now = clock.UtcNow;

            c.Status = ConsultationStatus.Completed;
            c.CompletedAtUtc = now;
            c.UpdatedAtUtc = now;
            c.WalkIn.Status = WalkInStatus.Completed;

            // The fee is COPIED into the invoice, so a later fee change never alters this bill.
            var invoice = new Invoice
            {
                ConsultationId = c.Id,
                Amount = fee,
                Status = fee == 0 ? InvoiceStatus.Paid : InvoiceStatus.Unpaid,   // nothing to collect when free
                CreatedAtUtc = now
            };
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();
            return OpResult<CompleteResultDto>.Created(ToResult(c.Id, invoice), "Consultation completed and invoice created.");
        });

    // ---------- helpers ----------

    private static CompleteResultDto ToResult(int consultationId, Invoice i) => new()
    {
        ConsultationId = consultationId, InvoiceId = i.Id, Amount = i.Amount, InvoiceStatus = i.Status
    };

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task<ConsultationDto?> LoadAsync(int id)
    {
        var dto = await (from c in db.Consultations.AsNoTracking()
                         where c.Id == id
                         select new ConsultationDto
                         {
                             Id = c.Id,
                             WalkInId = c.WalkInId,
                             PatientId = c.WalkIn!.PatientId,
                             PatientName = c.WalkIn.Patient!.FullName,
                             PatientDateOfBirth = c.WalkIn.Patient.DateOfBirth,
                             PatientGender = c.WalkIn.Patient.Gender,
                             DoctorId = c.WalkIn.DoctorId,
                             DoctorSpecialty = c.WalkIn.Doctor!.Specialty,
                             DoctorName = db.Users.Where(u => u.Id == c.WalkIn.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
                             VisitDate = c.WalkIn!.VisitDate,
                             TokenNumber = c.WalkIn.TokenNumber,
                             Complaint = c.Complaint,
                             Findings = c.Findings,
                             Diagnosis = c.Diagnosis,
                             Notes = c.Notes,
                             Status = c.Status,
                             StartedAtUtc = c.StartedAtUtc,
                             CompletedAtUtc = c.CompletedAtUtc,
                             InvoiceId = c.Invoice != null ? c.Invoice.Id : (int?)null,
                             RowVersion = c.RowVersion
                         }).FirstOrDefaultAsync();
        if (dto is null) return null;

        dto.Medicines = await db.Prescriptions.AsNoTracking()
            .Where(p => p.ConsultationId == id).OrderBy(p => p.SortOrder)
            .Select(p => new MedicineDto { MedicineName = p.MedicineName, Dose = p.Dose, Frequency = p.Frequency, Duration = p.Duration, Instructions = p.Instructions })
            .ToListAsync();
        return dto;
    }
}
