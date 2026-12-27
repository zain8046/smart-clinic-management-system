using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Doctor;

// The doctor's own queue for today. The server decides which doctor this is from the login, not from the URL.
public class TodayModel(PatientApiClient api) : ClinicPage(api)
{
    public List<WalkInVm> Queue { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var r = await Api.SendAsync<List<WalkInVm>>(HttpMethod.Get, "api/queue");
        if (r.Success && r.Data is not null) Queue = r.Data; else ShowErrors(r);
    }

    public async Task<IActionResult> OnPostCallNextAsync()
    {
        Remember(await Api.SendAsync<WalkInVm>(HttpMethod.Post, "api/queue/call-next"));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAbsentAsync(int id, string rowVersion)
    {
        Remember(await Api.SendAsync<WalkInVm>(HttpMethod.Post, $"api/walk-ins/{id}/absent", new { RowVersion = rowVersion }));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostStartAsync(int id)
    {
        var r = await Api.SendAsync<ConsultationVm>(HttpMethod.Post, $"api/walk-ins/{id}/consultation");
        if (r.Success && r.Data is not null) return RedirectToPage("Consultation", new { id = r.Data.Id });
        Remember(r);
        return RedirectToPage();
    }
}
