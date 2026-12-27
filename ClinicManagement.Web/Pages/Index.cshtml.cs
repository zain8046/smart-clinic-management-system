using System.Net.Http.Json;
using System.Text.Json;
using ClinicManagement.Web.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;

    public IndexModel(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public ClinicInfoViewModel? Clinic { get; private set; }
    public string? ErrorMessage { get; private set; }

    public List<WalkInVm>? Visits { get; private set; }
    public bool NeedsDoctorSetup { get; private set; }
    public int? Unpaid { get; private set; }

    public async Task OnGetAsync([Microsoft.AspNetCore.Mvc.FromServices] Services.PatientApiClient api)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var queue = await api.SendAsync<List<WalkInVm>>(HttpMethod.Get, "api/queue");
            if (queue.Success) Visits = queue.Data;
            else ErrorMessage = queue.Message;
            if (!User.IsInRole("Doctor"))
            {
                if (User.IsInRole("Admin"))
                {
                    var doctors = await api.SendAsync<List<DoctorVm>>(HttpMethod.Get, "api/doctors?includeInactive=true");
                    NeedsDoctorSetup = doctors.Success && doctors.Data?.Count == 0;
                    if (!doctors.Success) ErrorMessage ??= doctors.Message;
                }
                var bills = await api.SendAsync<List<InvoiceVm>>(HttpMethod.Get, "api/invoices?status=Unpaid");
                if (bills.Success) Unpaid = bills.Data?.Count;
                else ErrorMessage ??= bills.Message;
            }
        }
        var client = _httpClientFactory.CreateClient("ClinicApi");

        try
        {
            Clinic = await client.GetFromJsonAsync<ClinicInfoViewModel>(
                "api/clinic-info");

            if (Clinic is null)
                ErrorMessage = "The API returned no clinic information.";
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Cannot load clinic information. Check the API.";
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "The API took too long. Try again.";
        }
        catch (JsonException)
        {
            ErrorMessage = "The API response has an unexpected format.";
        }
    }
}
