using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;

namespace ClinicManagement.Web.Pages.Billing;

public class ReceiptModel(PatientApiClient api) : ClinicPage(api)
{
    public InvoiceVm? Invoice { get; private set; }
    public async Task OnGetAsync(int id)
    {
        var r = await Api.SendAsync<InvoiceVm>(HttpMethod.Get, $"api/invoices/{id}");
        if (r.Success) Invoice = r.Data; else ShowErrors(r);
    }
}
