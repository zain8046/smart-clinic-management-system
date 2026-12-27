using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages;

// Shared by the new pages: one place for "call the API" and "show an API error on the page".
public abstract class ClinicPage(PatientApiClient api) : PageModel
{
    protected PatientApiClient Api => api;

    protected void ShowErrors<T>(ApiResponse<T> r)
    {
        ModelState.AddModelError(string.Empty, r.Message);
        foreach (var e in r.Errors) ModelState.AddModelError(string.Empty, e);
    }

    // Used after a button on a list page: remember the outcome, then reload the page.
    protected void Remember<T>(ApiResponse<T> r)
    {
        if (r.Success) TempData["Flash"] = r.Message;
        else TempData["Error"] = string.Join(" ", new[] { r.Message }.Concat(r.Errors).Where(s => !string.IsNullOrWhiteSpace(s)));
    }
}
