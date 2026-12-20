using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages.Patients;

public class EditModel : PageModel
{
    private readonly PatientApiClient _api;
    public EditModel(PatientApiClient api) { _api = api; }

    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }
    [BindProperty]
    public PatientInput Input { get; set; } = new();
    public bool CanEdit { get; private set; } = true;

    public async Task OnGetAsync()
    {
        if (Id is null) return;
        var result = await _api.SendAsync<PatientViewModel>(
            HttpMethod.Get, $"api/patients/{Id}");
        if (!result.Success || result.Data is null)
        {
            CanEdit = false;
            ModelState.AddModelError(string.Empty, result.Message);
            return;
        }
        var patient = result.Data;
        Input = new PatientInput
        {
            FullName = patient.FullName, DateOfBirth = patient.DateOfBirth,
            Phone = patient.Phone, Address = patient.Address,
            Email = patient.Email, Gender = patient.Gender
        };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var method = Id is null ? HttpMethod.Post : HttpMethod.Put;
        var path = Id is null ? "api/patients" : $"api/patients/{Id}";
        var result = await _api.SendAsync<PatientViewModel>(method, path, Input);
        if (result.Success && result.Data is not null)
            return RedirectToPage("Details", new { id = result.Data.Id });

        ModelState.AddModelError(string.Empty, result.Message);
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
        return Page();
    }
}
