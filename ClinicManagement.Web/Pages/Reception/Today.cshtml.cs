using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Reception;

// Reception's live view of the waiting room, plus the commands reception is allowed to give.
public class TodayModel(PatientApiClient api) : ClinicPage(api)
{
    [BindProperty(SupportsGet = true)] public DateOnly? Date { get; set; }
    [BindProperty(SupportsGet = true)] public int? DoctorId { get; set; }
    public List<WalkInVm> Queue { get; private set; } = new();
    public List<DoctorVm> Doctors { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var d = await Api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors");
        if (d.Success && d.Data is not null) Doctors = d.Data;
        var path = "api/queue?";
        if (Date is not null) path += $"date={Date:yyyy-MM-dd}&";
        if (DoctorId is not null) path += $"doctorId={DoctorId}";
        var r = await Api.SendAsync<List<WalkInVm>>(HttpMethod.Get, path);
        if (r.Success && r.Data is not null) Queue = r.Data; else ShowErrors(r);
    }

    // An absent patient came back: same token, new place at the back of the line.
    public async Task<IActionResult> OnPostRejoinAsync(int id, string rowVersion)
    {
        Remember(await Api.SendAsync<WalkInVm>(HttpMethod.Post, $"api/walk-ins/{id}/rejoin", new { RowVersion = rowVersion }));
        return RedirectToPage(new { Date, DoctorId });
    }

    public async Task<IActionResult> OnPostCancelAsync(int id, string rowVersion, string reason)
    {
        Remember(await Api.SendAsync<WalkInVm>(HttpMethod.Post, $"api/walk-ins/{id}/cancel", new { Reason = reason, RowVersion = rowVersion }));
        return RedirectToPage(new { Date, DoctorId });
    }

    // End of day for one doctor: anyone still Waiting or Absent is cancelled with a reason.
    public async Task<IActionResult> OnPostCloseDayAsync(int doctorId)
    {
        Remember(await Api.SendAsync<int>(HttpMethod.Post, "api/queue/close-day", new { DoctorId = doctorId }));
        return RedirectToPage(new { Date, DoctorId });
    }
}
