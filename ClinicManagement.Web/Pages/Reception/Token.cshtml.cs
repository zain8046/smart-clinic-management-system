using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;

namespace ClinicManagement.Web.Pages.Reception;

// A small printable slip. It shows the token, the doctor and the date. No medical data.
public class TokenModel(PatientApiClient api) : ClinicPage(api)
{
    public WalkInVm? Visit { get; private set; }
    public async Task OnGetAsync(int id, DateOnly date)
    {
        var r = await Api.SendAsync<List<WalkInVm>>(HttpMethod.Get, $"api/queue?date={date:yyyy-MM-dd}");
        if (!r.Success) { ShowErrors(r); return; }
        Visit = r.Data?.FirstOrDefault(w => w.Id == id);
    }
}
