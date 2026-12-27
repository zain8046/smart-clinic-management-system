using System.Security.Claims;
using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace ClinicManagement.Web.Pages.Account;
public class LoginModel(PatientApiClient api) : PageModel
{
    [BindProperty] public LoginRequest Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var result = await api.SendAsync<LoginResult>(HttpMethod.Post, "api/auth/login", Input);
        if (!result.Success || result.Data is null)
        {
            ModelState.AddModelError("", result.Message);
            return Page();
        }
        var data = result.Data;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, data.Staff.Id),
            new(ClaimTypes.Name, data.Staff.FullName)
        };
        claims.AddRange(data.Staff.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = false, AllowRefresh = false,
            ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(data.ExpiresAtUtc, DateTimeKind.Utc))
        };
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = data.AccessToken }]);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity), properties);
        var home = data.Staff.Roles.Contains("Doctor") ? "/Doctor/Today" : "/Patients";
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : home);
    }
}
