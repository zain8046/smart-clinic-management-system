using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

// All the queue rules live here because they must run INSIDE the database transaction.
// Each public method that changes data follows the same recipe (see DoctorTransaction):
//   lock the doctor row -> re-read the visit -> check the rules -> save -> commit.
public class QueueRepository(ClinicDbContext db, IClinicClock clock) : IQueueRepository
{
    private static readonly WalkInStatus[] Unfinished =
        [WalkInStatus.Waiting, WalkInStatus.Called, WalkInStatus.InConsultation, WalkInStatus.Absent];

    // ---------- reading ----------

    public async Task<List<WalkInDto>> GetQueueAsync(DateOnly date, int? doctorId, bool earlierOpen) =>
        await Project(db.WalkIns.AsNoTracking()
                .Where(w => doctorId == null || w.DoctorId == doctorId)
                .Where(w => earlierOpen
                    ? w.VisitDate < date && Unfinished.Contains(w.Status)
                    : w.VisitDate == date)
                .OrderBy(w => w.DoctorId).ThenBy(w => w.QueueOrder))
            .ToListAsync();

    private IQueryable<WalkInDto> Project(IQueryable<WalkIn> q) =>
        q.Select(w => new WalkInDto
        {
            Id = w.Id,
            PatientId = w.PatientId,
            PatientName = w.Patient!.FullName,
            DoctorId = w.DoctorId,
            DoctorName = db.Users.Where(u => u.Id == w.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
            VisitDate = w.VisitDate,
            TokenNumber = w.TokenNumber,
            QueueOrder = w.QueueOrder,
            Status = w.Status,
            ArrivedAtUtc = w.ArrivedAtUtc,
            CalledAtUtc = w.CalledAtUtc,
            CancellationReason = w.CancellationReason,
            ConsultationId = w.Consultation != null ? w.Consultation.Id : (int?)null,
            RowVersion = w.RowVersion
        });

    private async Task<WalkInDto> LoadDtoAsync(int id) =>
        await Project(db.WalkIns.AsNoTracking().Where(w => w.Id == id)).FirstAsync();

    // ---------- check-in ----------

    public Task<OpResult<WalkInDto>> CheckInAsync(int patientId, int doctorId, string userId) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var today = clock.Today;
            var now = clock.Now;

            var doctor = await db.Doctors.AsNoTracking().FirstAsync(d => d.Id == doctorId);
            if (!doctor.IsActive)
                return OpResult<WalkInDto>.Fail(Outcome.BadRequest, "This doctor is not accepting patients.");

            if (!await db.Patients.AnyAsync(p => p.Id == patientId))
                return OpResult<WalkInDto>.Fail(Outcome.NotFound, "Patient not found.");

            var schedule = await db.DoctorSchedules.AsNoTracking()
                .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.WorkDate == today);
            if (schedule is null)
                return OpResult<WalkInDto>.Fail(Outcome.BadRequest, "This doctor has no working period today.");
            if (now < schedule.StartTime || now >= schedule.EndTime)
                return OpResult<WalkInDto>.Fail(Outcome.BadRequest,
                    $"Outside working hours. Check-in is open {schedule.StartTime:HH:mm} to {schedule.EndTime:HH:mm}.");

            var already = await db.WalkIns.AsNoTracking()
                .Where(w => w.PatientId == patientId && w.DoctorId == doctorId && (w.VisitDate == today && Unfinished.Contains(w.Status) || w.Status == WalkInStatus.InConsultation))
                .Select(w => new { w.TokenNumber, w.Status })
                .FirstOrDefaultAsync();
            if (already is not null)
                return OpResult<WalkInDto>.Fail(Outcome.Conflict,
                    $"This patient already has an unfinished visit (token {already.TokenNumber}, {already.Status}).");

            // Cancelled visits are counted too, so a token number is never handed out twice.
            var maxToken = await db.WalkIns.Where(w => w.DoctorId == doctorId && w.VisitDate == today)
                .MaxAsync(w => (int?)w.TokenNumber) ?? 0;
            var maxOrder = await db.WalkIns.Where(w => w.DoctorId == doctorId && w.VisitDate == today)
                .MaxAsync(w => (int?)w.QueueOrder) ?? 0;

            var visit = new WalkIn
            {
                PatientId = patientId,
                DoctorId = doctorId,
                DoctorScheduleId = schedule.Id,
                VisitDate = today,
                TokenNumber = maxToken + 1,
                QueueOrder = maxOrder + 1,
                Status = WalkInStatus.Waiting,
                ArrivedAtUtc = clock.UtcNow,
                CreatedByUserId = userId
            };
            db.WalkIns.Add(visit);
            await db.SaveChangesAsync();
            return OpResult<WalkInDto>.Created(await LoadDtoAsync(visit.Id), $"Arrival confirmed. Token {visit.TokenNumber}.");
        });

    // ---------- doctor actions ----------

    public Task<OpResult<WalkInDto>> CallNextAsync(int doctorId) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var today = clock.Today;

            // Only one patient may be "in the doctor's hands" at a time.
            var busy = await db.WalkIns.AnyAsync(w => w.DoctorId == doctorId
                && (w.Status == WalkInStatus.Called || w.Status == WalkInStatus.InConsultation));
            if (busy)
                return OpResult<WalkInDto>.Fail(Outcome.Conflict, "You already have a patient called or in consultation. Finish or release them first.");

            var next = await db.WalkIns.Where(w => w.DoctorId == doctorId && w.VisitDate == today && w.Status == WalkInStatus.Waiting)
                .OrderBy(w => w.QueueOrder).FirstOrDefaultAsync();
            if (next is null)
                return OpResult<WalkInDto>.Ok(default!, "No patients are waiting.");

            next.Status = WalkInStatus.Called;
            next.CalledAtUtc = clock.UtcNow;
            await db.SaveChangesAsync();
            return OpResult<WalkInDto>.Ok(await LoadDtoAsync(next.Id), $"Token {next.TokenNumber} called.");
        });

    public Task<OpResult<WalkInDto>> MarkAbsentAsync(int doctorId, int walkInId, byte[] rowVersion) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var visit = await db.WalkIns.FirstOrDefaultAsync(w => w.Id == walkInId);
            if (visit is null) return OpResult<WalkInDto>.Fail(Outcome.NotFound, "Visit not found.");
            if (visit.DoctorId != doctorId) return OpResult<WalkInDto>.Fail(Outcome.Forbidden, "This visit belongs to another doctor.");
            if (visit.Status != WalkInStatus.Called)
                return OpResult<WalkInDto>.Fail(Outcome.Conflict, "Only a called patient can be marked absent.");

            db.Entry(visit).Property(w => w.RowVersion).OriginalValue = rowVersion;
            visit.Status = WalkInStatus.Absent;
            await db.SaveChangesAsync();
            return OpResult<WalkInDto>.Ok(await LoadDtoAsync(walkInId), "Patient marked absent.");
        });

    // ---------- reception actions ----------

    public async Task<OpResult<WalkInDto>> RejoinAsync(int walkInId, byte[] rowVersion)
    {
        var doctorId = await DoctorOfVisitAsync(walkInId);
        if (doctorId is null) return OpResult<WalkInDto>.Fail(Outcome.NotFound, "Visit not found.");

        return await DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var visit = await db.WalkIns.FirstAsync(w => w.Id == walkInId);
            if (visit.Status != WalkInStatus.Absent)
                return OpResult<WalkInDto>.Fail(Outcome.Conflict, "Only an absent patient can rejoin the queue.");

            // A patient can only come back while the doctor is still open (and only on the same day).
            var schedule = await db.DoctorSchedules.AsNoTracking().FirstOrDefaultAsync(s => s.Id == visit.DoctorScheduleId);
            if (visit.VisitDate != clock.Today || schedule is null || clock.Now >= schedule.EndTime)
                return OpResult<WalkInDto>.Fail(Outcome.BadRequest, "The doctor's working period is over, so this patient cannot rejoin.");

            var maxOrder = await db.WalkIns.Where(w => w.DoctorId == visit.DoctorId && w.VisitDate == visit.VisitDate)
                .MaxAsync(w => (int?)w.QueueOrder) ?? 0;

            db.Entry(visit).Property(w => w.RowVersion).OriginalValue = rowVersion;
            visit.QueueOrder = maxOrder + 1;     // joins at the END of the line...
            visit.Status = WalkInStatus.Waiting; // ...but keeps the same TokenNumber
            visit.RejoinedAtUtc = clock.UtcNow;
            await db.SaveChangesAsync();
            return OpResult<WalkInDto>.Ok(await LoadDtoAsync(walkInId), $"Token {visit.TokenNumber} is back in the queue, at the end.");
        });
    }

    public async Task<OpResult<WalkInDto>> CancelAsync(int walkInId, string userId, string reason, byte[] rowVersion)
    {
        var doctorId = await DoctorOfVisitAsync(walkInId);
        if (doctorId is null) return OpResult<WalkInDto>.Fail(Outcome.NotFound, "Visit not found.");

        return await DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var visit = await db.WalkIns.FirstAsync(w => w.Id == walkInId);
            if (reason.Length < 3) return OpResult<WalkInDto>.Fail(Outcome.BadRequest, "Enter a cancellation reason.");
            if (visit.Status is not (WalkInStatus.Waiting or WalkInStatus.Called or WalkInStatus.Absent))
                return OpResult<WalkInDto>.Fail(Outcome.Conflict, $"A visit that is {visit.Status} can no longer be cancelled.");

            db.Entry(visit).Property(w => w.RowVersion).OriginalValue = rowVersion;
            visit.Status = WalkInStatus.Cancelled;
            visit.CancelledAtUtc = clock.UtcNow;
            visit.CancelledByUserId = userId;
            visit.CancellationReason = reason;
            await db.SaveChangesAsync();
            return OpResult<WalkInDto>.Ok(await LoadDtoAsync(walkInId), $"Token {visit.TokenNumber} cancelled. The number is not reused.");
        });
    }

    // End of day housekeeping: nobody stays "Waiting" or "Absent" overnight; we never roll visits into tomorrow.
    public Task<OpResult<int>> CloseDayAsync(int doctorId, string userId, DateOnly visitDate) =>
        DoctorTransaction.RunAsync(db, doctorId, async () =>
        {
            var today = clock.Today;
            if (visitDate != today)
                return OpResult<int>.Fail(Outcome.Conflict, "Only today's queue can be closed.");
            var period = await db.DoctorSchedules.SingleOrDefaultAsync(s => s.DoctorId == doctorId && s.WorkDate == today);
            if (period is null || clock.Now < period.EndTime)
                return OpResult<int>.Fail(Outcome.Conflict, "Close the queue only after the doctor's working hours end.");
            if (await db.WalkIns.AnyAsync(w => w.DoctorId == doctorId && w.VisitDate == today &&
                (w.Status == WalkInStatus.Called || w.Status == WalkInStatus.InConsultation)))
                return OpResult<int>.Fail(Outcome.Conflict, "Finish the active visit before closing the queue.");
            var open = await db.WalkIns.Where(w => w.DoctorId == doctorId && w.VisitDate == today
                && (w.Status == WalkInStatus.Waiting || w.Status == WalkInStatus.Absent)).ToListAsync();
            foreach (var visit in open)
            {
                visit.Status = WalkInStatus.Cancelled;
                visit.CancelledAtUtc = clock.UtcNow;
                visit.CancelledByUserId = userId;
                visit.CancellationReason = "Clinic day closed before the patient was seen.";
            }
            await db.SaveChangesAsync();
            return OpResult<int>.Ok(open.Count, open.Count == 0 ? "Nothing to close." : $"{open.Count} unresolved visit(s) cancelled.");
        });

    private Task<int?> DoctorOfVisitAsync(int walkInId) =>
        db.WalkIns.AsNoTracking().Where(w => w.Id == walkInId).Select(w => (int?)w.DoctorId).FirstOrDefaultAsync();
}
