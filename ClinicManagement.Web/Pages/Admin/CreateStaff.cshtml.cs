using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace ClinicManagement.Web.Pages.Admin;
public class CreateStaffModel(PatientApiClient api) : PageModel
{
    [BindProperty] public CreateStaffRequest Input { get; set; } = new();
    [TempData] public string? Message { get; set; }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var result = await api.SendAsync<StaffDto>(HttpMethod.Post, "api/auth/staff", Input);
        if (result.Success)
        {
            Message = "Staff account created. The staff member can now sign in.";
            return RedirectToPage();
        }
        ModelState.AddModelError("", result.Message);
        foreach (var error in result.Errors) ModelState.AddModelError("", error);
        return Page();
    }
}
