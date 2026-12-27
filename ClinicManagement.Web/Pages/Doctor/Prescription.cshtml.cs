using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;

namespace ClinicManagement.Web.Pages.Doctor;

// Printable prescription for a COMPLETED consultation.
public class PrescriptionModel(PatientApiClient api) : ClinicPage(api)
{
    public ConsultationVm? Consultation { get; private set; }
    public async Task OnGetAsync(int id)
    {
        var r = await Api.SendAsync<ConsultationVm>(HttpMethod.Get, $"api/consultations/{id}");
        if (r.Success) Consultation = r.Data; else ShowErrors(r);
    }
}
