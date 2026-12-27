using ClinicManagement.Application.Common;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Interfaces.Repositories;
using ClinicManagement.Application.Interfaces.Services;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Services;

public class BillingService(IBillingRepository billing) : IBillingService
{
    public async Task<OpResult<List<InvoiceSummaryDto>>> ListAsync(string? status)
    {
        if (!string.IsNullOrWhiteSpace(status) && !Enum.GetNames<InvoiceStatus>().Contains(status, StringComparer.OrdinalIgnoreCase))
            return OpResult<List<InvoiceSummaryDto>>.Fail(Outcome.BadRequest, "Status must be Unpaid or Paid.");
        return OpResult<List<InvoiceSummaryDto>>.Ok(await billing.ListAsync(status), "Invoices retrieved successfully.");
    }

    public Task<OpResult<InvoiceDetailDto>> GetAsync(int invoiceId) => billing.GetAsync(invoiceId);

    public Task<OpResult<InvoiceDetailDto>> PayAsync(string userId, int invoiceId, PayDto input) =>
        billing.PayAsync(invoiceId, userId, input);
}
