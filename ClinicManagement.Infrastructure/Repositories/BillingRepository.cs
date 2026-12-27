using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Repositories;

// Billing never touches diagnosis, notes or medicines. It only joins as far as who/when/how much.
public class BillingRepository(ClinicDbContext db, IClinicClock clock) : IBillingRepository
{
    public async Task<List<InvoiceSummaryDto>> ListAsync(string? status)
    {
        var q = db.Invoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InvoiceStatus>(status, true, out var parsed))
            q = q.Where(i => i.Status == parsed);
        return await q.OrderByDescending(i => i.CreatedAtUtc)
            .Select(i => new InvoiceSummaryDto
            {
                Id = i.Id,
                WalkInId = i.Consultation!.WalkInId,
                PatientId = i.Consultation.WalkIn!.PatientId,
                PatientName = i.Consultation.WalkIn.Patient!.FullName,
                DoctorName = db.Users.Where(u => u.Id == i.Consultation.WalkIn.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
                VisitDate = i.Consultation.WalkIn.VisitDate,
                TokenNumber = i.Consultation.WalkIn.TokenNumber,
                Amount = i.Amount,
                Status = i.Status,
                CreatedAtUtc = i.CreatedAtUtc
            }).ToListAsync();
    }

    public async Task<OpResult<InvoiceDetailDto>> GetAsync(int invoiceId)
    {
        var dto = await LoadAsync(invoiceId);
        return dto is null
            ? OpResult<InvoiceDetailDto>.Fail(Outcome.NotFound, "Invoice not found.")
            : OpResult<InvoiceDetailDto>.Ok(dto, "Invoice retrieved successfully.");
    }

    // One transaction: insert the Payment AND mark the Invoice Paid. Either both happen or neither.
    public async Task<OpResult<InvoiceDetailDto>> PayAsync(int invoiceId, string userId, PayDto input)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
            if (invoice is null)
                return OpResult<InvoiceDetailDto>.Fail(Outcome.NotFound, "Invoice not found.");
            if (invoice.Status == InvoiceStatus.Paid)
                return OpResult<InvoiceDetailDto>.Fail(Outcome.Conflict, $"Invoice {invoice.Id} is already paid. Open its receipt instead.");
            if (input.Amount != invoice.Amount)
                return OpResult<InvoiceDetailDto>.Fail(Outcome.BadRequest, $"Enter the full amount due: {invoice.Amount:0.00}. Part payments are not supported.");
            if (!Enum.IsDefined(input.Method))
                return OpResult<InvoiceDetailDto>.Fail(Outcome.BadRequest, "Choose Cash or ManualElectronic.");

            db.Entry(invoice).Property(i => i.RowVersion).OriginalValue = input.RowVersion;
            invoice.Status = InvoiceStatus.Paid;
            db.Payments.Add(new Payment
            {
                InvoiceId = invoice.Id,
                Amount = invoice.Amount,
                Method = input.Method,
                PaidAtUtc = clock.UtcNow,       // set by the server
                ReceivedByUserId = userId       // the signed-in staff member, from the token
            });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OpResult<InvoiceDetailDto>.Fail(Outcome.Conflict, "This invoice was just changed or paid by someone else. Refresh and check its receipt.");
        }
        catch (DbUpdateException ex) when (DoctorTransaction.IsUniqueViolation(ex))
        {
            return OpResult<InvoiceDetailDto>.Fail(Outcome.Conflict, "A payment already exists for this invoice. Open its receipt instead.");
        }
        return OpResult<InvoiceDetailDto>.Ok((await LoadAsync(invoiceId))!, "Payment recorded.");
    }

    private async Task<InvoiceDetailDto?> LoadAsync(int id)
    {
        var dto = await db.Invoices.AsNoTracking().Where(i => i.Id == id)
            .Select(i => new InvoiceDetailDto
            {
                Id = i.Id,
                WalkInId = i.Consultation!.WalkInId,
                PatientId = i.Consultation.WalkIn!.PatientId,
                PatientName = i.Consultation.WalkIn.Patient!.FullName,
                DoctorName = db.Users.Where(u => u.Id == i.Consultation.WalkIn.Doctor!.UserId).Select(u => u.FullName).FirstOrDefault() ?? "",
                VisitDate = i.Consultation.WalkIn.VisitDate,
                TokenNumber = i.Consultation.WalkIn.TokenNumber,
                Amount = i.Amount,
                Status = i.Status,
                CreatedAtUtc = i.CreatedAtUtc,
                RowVersion = i.RowVersion
            }).FirstOrDefaultAsync();
        if (dto is null) return null;

        dto.Payment = await db.Payments.AsNoTracking().Where(p => p.InvoiceId == id)
            .Select(p => new PaymentDto
            {
                Id = p.Id,
                Amount = p.Amount,
                Method = p.Method,
                PaidAtUtc = p.PaidAtUtc,
                ReceivedByName = db.Users.Where(u => u.Id == p.ReceivedByUserId).Select(u => u.FullName).FirstOrDefault() ?? ""
            }).FirstOrDefaultAsync();
        return dto;
    }
}
