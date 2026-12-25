using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages.Patients;

public class DetailsModel : PageModel
{
    private readonly PatientApiClient _api;
    public DetailsModel(PatientApiClient api) { _api = api; }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }
    [BindProperty]
    public bool ConfirmDelete { get; set; }
    public PatientViewModel? Patient { get; private set; }

    public async Task OnGetAsync()
    {
        var result = await _api.SendAsync<PatientViewModel>(
            HttpMethod.Get, $"api/patients/{Id}");
        if (result.Success) Patient = result.Data;
        else ModelState.AddModelError(string.Empty, result.Message);
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (!User.IsInRole("Admin")) return Forbid();
        if (!ConfirmDelete)
        {
            ModelState.AddModelError(string.Empty, "Tick the confirmation first.");
            await OnGetAsync();
            return Page();
        }
        var result = await _api.SendAsync<object>(
            HttpMethod.Delete, $"api/patients/{Id}");
        if (result.Success) return RedirectToPage("Index");
        ModelState.AddModelError(string.Empty, result.Message);
        await OnGetAsync();
        return Page();
    }
}
