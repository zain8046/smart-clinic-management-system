using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Billing;

public class DetailsModel(PatientApiClient api) : ClinicPage(api)
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string Method { get; set; } = "Cash";
    public InvoiceVm? Invoice { get; private set; }

    public async Task OnGetAsync() => await LoadAsync();

    // Only the amount shown on screen, the method and the version are sent. Time and cashier are set by the server.
    public async Task<IActionResult> OnPostPayAsync(decimal amount, string rowVersion)
    {
        var r = await Api.SendAsync<InvoiceVm>(HttpMethod.Post, $"api/invoices/{Id}/pay", new { Amount = amount, Method, RowVersion = rowVersion });
        if (r.Success) { TempData["Flash"] = r.Message; return RedirectToPage("Receipt", new { id = Id }); }
        ShowErrors(r);
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        var r = await Api.SendAsync<InvoiceVm>(HttpMethod.Get, $"api/invoices/{Id}");
        if (r.Success) Invoice = r.Data; else ShowErrors(r);
    }
}
