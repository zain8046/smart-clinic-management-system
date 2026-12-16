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

    public async Task OnGetAsync()
    {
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