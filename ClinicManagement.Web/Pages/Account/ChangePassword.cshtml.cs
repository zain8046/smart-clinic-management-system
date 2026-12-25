using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace ClinicManagement.Web.Pages.Account;
public class ChangePasswordModel(PatientApiClient api) : PageModel
{
    [BindProperty] public ChangePasswordRequest Input { get; set; } = new();
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var result = await api.SendAsync<bool>(HttpMethod.Post, "api/auth/change-password", Input);
        if (result.Success)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("Login");
        }
        ModelState.AddModelError("", result.Message);
        foreach (var error in result.Errors) ModelState.AddModelError("", error);
        return Page();
    }
}
