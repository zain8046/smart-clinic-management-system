using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Doctors;

public class EditModel(PatientApiClient api) : ClinicPage(api)
{
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public DoctorInput Input { get; set; } = new();
    public List<StaffOptionVm> StaffOptions { get; private set; } = new();
    public string DoctorName { get; private set; } = "";

    public async Task OnGetAsync()
    {
        if (Id is null) { await LoadOptionsAsync(); return; }
        var r = await Api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors?includeInactive=true");
        var d = r.Data?.FirstOrDefault(x => x.Id == Id);
        if (d is null) { ModelState.AddModelError(string.Empty, "Doctor not found."); return; }
        DoctorName = d.FullName;
        Input = new DoctorInput { UserId = d.UserId, Specialty = d.Specialty, ConsultationFee = d.ConsultationFee, IsActive = d.IsActive };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { await ReloadAsync(); return Page(); }

        var result = Id is null
            ? await Api.SendAsync<DoctorVm>(HttpMethod.Post, "api/doctors",
                new { Input.UserId, Input.Specialty, Input.ConsultationFee })
            : await Api.SendAsync<DoctorVm>(HttpMethod.Put, $"api/doctors/{Id}",
                new { Input.Specialty, Input.ConsultationFee, Input.IsActive });

        if (result.Success) { TempData["Flash"] = result.Message; return RedirectToPage("Index"); }
        ShowErrors(result);
        await ReloadAsync();
        return Page();
    }

    private async Task ReloadAsync()
    {
        if (Id is null) await LoadOptionsAsync();
        else
        {
            var r = await Api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors?includeInactive=true");
            DoctorName = r.Data?.FirstOrDefault(x => x.Id == Id)?.FullName ?? "";
        }
    }

    private async Task LoadOptionsAsync()
    {
        var r = await Api.SendAsync<List<StaffOptionVm>>(HttpMethod.Get, "api/doctors/staff-options");
        if (r.Success && r.Data is not null) StaffOptions = r.Data; else ShowErrors(r);
    }
}
