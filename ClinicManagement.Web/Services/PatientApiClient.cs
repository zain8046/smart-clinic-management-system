using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicManagement.Web.Models;

namespace ClinicManagement.Web.Services;

public class PatientApiClient(IHttpClientFactory factory, IHttpContextAccessor accessor)
{
    public async Task<ApiResponse<T>> SendAsync<T>(
        HttpMethod method, string path, object? body = null)
    {
        var client = factory.CreateClient("ClinicApi");
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);

        try
        {
            using var response = await client.SendAsync(request);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && path != "api/auth/login")
            {
                if (accessor.HttpContext is { } context)
                    await context.SignOutAsync();
                return ApiResponse<T>.CreateFailure("Your session has ended. Please sign in again.");
            }
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return ApiResponse<T>.CreateFailure("Your role cannot perform this action.");
            if ((int)response.StatusCode == 429)
                return ApiResponse<T>.CreateFailure("Too many login attempts. Wait one minute and try again.");
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
            if (result is null)
                return ApiResponse<T>.CreateFailure("The API returned an empty response.");
            if (!response.IsSuccessStatusCode) result.Success = false;
            return result;
        }
        catch (HttpRequestException)
        {
            return ApiResponse<T>.CreateFailure("Cannot reach the API. Check it is running.");
        }
        catch (TaskCanceledException)
        {
            return ApiResponse<T>.CreateFailure("The API request timed out. Try again.");
        }
        catch (JsonException)
        {
            return ApiResponse<T>.CreateFailure("Unexpected API response. Check API logs.");
        }
    }
}
