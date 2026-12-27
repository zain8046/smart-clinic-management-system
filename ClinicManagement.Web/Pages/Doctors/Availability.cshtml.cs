using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Doctors;

// Doctor only: "I will work on this date from this time to that time."
// Reception cannot check a patient in outside these hours.
public class AvailabilityModel(PatientApiClient api) : ClinicPage(api)
{
    public ScheduleInput Input { get; set; } = new();
    public List<ScheduleVm> Schedules { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Input.WorkDate = Fmt.Today;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(ScheduleInput input)
    {
        Input = input;
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        var r = await Api.SendAsync<ScheduleVm>(HttpMethod.Post, "api/doctor-schedules",
            new { WorkDate = Input.WorkDate, StartTime = Input.StartTime, EndTime = Input.EndTime });
        if (r.Success) { TempData["Flash"] = r.Message; return RedirectToPage(); }
        ShowErrors(r);
        await LoadAsync();
        return Page();
    }

    // Change the hours of one existing day (only possible while nobody has checked in).
    public async Task<IActionResult> OnPostEditAsync(int scheduleId, DateOnly workDate, TimeOnly? startTime, TimeOnly? endTime)
    {
        if (!ModelState.IsValid || startTime is null || endTime is null)
        {
            TempData["Error"] = "Enter valid start and end times.";
            return RedirectToPage();
        }
        var r = await Api.SendAsync<ScheduleVm>(HttpMethod.Put, $"api/doctor-schedules/{scheduleId}",
            new { WorkDate = workDate, StartTime = startTime, EndTime = endTime });
        Remember(r);
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var r = await Api.SendAsync<List<ScheduleVm>>(HttpMethod.Get, "api/doctor-schedules");
        if (r.Success && r.Data is not null) Schedules = r.Data;
        else ModelState.AddModelError(string.Empty, r.Message);
    }
}
