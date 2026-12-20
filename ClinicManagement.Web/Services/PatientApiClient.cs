using System.Net.Http.Json;
using System.Text.Json;
using ClinicManagement.Web.Models;

namespace ClinicManagement.Web.Services;

public class PatientApiClient
{
    private readonly IHttpClientFactory _factory;

    public PatientApiClient(IHttpClientFactory factory)
    {
        _factory = factory;
    }

    public async Task<ApiResponse<T>> SendAsync<T>(
        HttpMethod method, string path, object? body = null)
    {
        var client = _factory.CreateClient("ClinicApi");
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);

        try
        {
            using var response = await client.SendAsync(request);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
            if (result is null)
                return ApiResponse<T>.Fail("The API returned an empty response.");
            if (!response.IsSuccessStatusCode) result.Success = false;
            return result;
        }
        catch (HttpRequestException)
        {
            return ApiResponse<T>.Fail("Cannot reach the API. Check it is running.");
        }
        catch (TaskCanceledException)
        {
            return ApiResponse<T>.Fail("The API request timed out. Try again.");
        }
        catch (JsonException)
        {
            return ApiResponse<T>.Fail("Unexpected API response. Check API logs.");
        }
    }
}
