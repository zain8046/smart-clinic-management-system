using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages.Patients;

public class IndexModel : PageModel
{
    private readonly PatientApiClient _api;
    public IndexModel(PatientApiClient api) { _api = api; }

    [BindProperty(SupportsGet = true)]
    public string? Term { get; set; }
    public List<PatientViewModel> Patients { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        var path = "api/patients?term=" + Uri.EscapeDataString(Term ?? "");
        var result = await _api.SendAsync<List<PatientViewModel>>(
            HttpMethod.Get, path);
        if (result.Success && result.Data is not null)
            Patients = result.Data;
        else
            ErrorMessage = result.Message;
    }
}
