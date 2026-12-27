using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Reception;

// A patient walks in: find them (Module 2 search), pick a doctor, press Check in.
// The server chooses the date, the time, the token number and the status. We only send two ids.
public class CheckInModel(PatientApiClient api) : ClinicPage(api)
{
    [BindProperty(SupportsGet = true)] public int? SelectedPatient { get; set; }
    [BindProperty(SupportsGet = true)] public string? Term { get; set; }
    public List<PatientViewModel> Patients { get; private set; } = new();
    public List<DoctorVm> Doctors { get; private set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAsync(int patientId, int doctorId)
    {
        var r = await Api.SendAsync<WalkInVm>(HttpMethod.Post, "api/walk-ins", new { PatientId = patientId, DoctorId = doctorId });
        if (r.Success && r.Data is not null)
        {
            TempData["Flash"] = r.Message;
            return RedirectToPage("Token", new { id = r.Data.Id, date = r.Data.VisitDate.ToString("yyyy-MM-dd") });
        }
        ShowErrors(r);
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        var d = await Api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors");
        if (d.Success && d.Data is not null) Doctors = d.Data.Where(x => x.IsActive).ToList(); else ShowErrors(d);
        if (SelectedPatient is int id)
        {
            var selected = await Api.SendAsync<PatientViewModel>(HttpMethod.Get, $"api/patients/{id}");
            if (selected.Success && selected.Data is not null) Patients.Add(selected.Data);
            else ShowErrors(selected);
        }
        else if (!string.IsNullOrWhiteSpace(Term))
        {
            var p = await Api.SendAsync<List<PatientViewModel>>(HttpMethod.Get, "api/patients?term=" + Uri.EscapeDataString(Term));
            if (p.Success && p.Data is not null) Patients = p.Data; else ShowErrors(p);
        }
    }
}
