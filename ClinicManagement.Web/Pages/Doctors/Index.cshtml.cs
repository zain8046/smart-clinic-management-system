using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;

namespace ClinicManagement.Web.Pages.Doctors;

// Admin: who the clinic's doctors are, their fee, and whether they are active.
public class IndexModel(PatientApiClient api) : ClinicPage(api)
{
    public List<DoctorVm> Doctors { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        var r = await Api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors?includeInactive=true");
        if (r.Success && r.Data is not null) Doctors = r.Data; else ErrorMessage = r.Message;
    }
}
