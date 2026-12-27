using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.Web.Pages;

// Shared by the new pages: one place for "call the API" and "show an API error on the page".
public abstract class ClinicPage(PatientApiClient api) : PageModel
{
    protected PatientApiClient Api => api;

    public List<DateOnly> EarlierDates { get; private set; } = [];

    protected async Task<List<WalkInVm>> LoadQueueAsync(DateOnly? date, int? doctorId = null)
    {
        var filter = doctorId.HasValue ? $"&doctorId={doctorId}" : "";
        var visitDate = date ?? Fmt.Today;
        if (visitDate == Fmt.Today)
        {
            var earlier = await Api.SendAsync<List<WalkInVm>>(HttpMethod.Get, "api/queue?earlierOpen=true" + filter);
            if (earlier.Success && earlier.Data is not null)
                EarlierDates = earlier.Data.Select(w => w.VisitDate).Distinct().OrderDescending().ToList();
            else ShowErrors(earlier);
        }

        var result = await Api.SendAsync<List<WalkInVm>>(HttpMethod.Get, $"api/queue?date={visitDate:yyyy-MM-dd}" + filter);
        if (!result.Success || result.Data is null) { ShowErrors(result); return []; }
        return result.Data.OrderBy(w => w.Status switch
        {
            "Called" or "InConsultation" => 0,
            "Waiting" => 1,
            "Absent" => 2,
            _ => 3
        }).ThenBy(w => w.DoctorId).ThenBy(w => w.QueueOrder).ToList();
    }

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
