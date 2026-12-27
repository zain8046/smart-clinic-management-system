using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;

namespace ClinicManagement.Web.Pages.Billing;

// Reception's list of bills. Amounts and names only. No diagnosis, no medicines.
public class IndexModel(PatientApiClient api) : ClinicPage(api)
{
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public string? Status { get; set; } = "Unpaid";
    public List<InvoiceVm> Invoices { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var path = string.IsNullOrWhiteSpace(Status) ? "api/invoices" : $"api/invoices?status={Uri.EscapeDataString(Status)}";
        var r = await Api.SendAsync<List<InvoiceVm>>(HttpMethod.Get, path);
        if (r.Success && r.Data is not null) Invoices = r.Data; else ShowErrors(r);
    }
}
