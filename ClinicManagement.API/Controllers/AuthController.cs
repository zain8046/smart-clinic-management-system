using ClinicManagement.Application.Common;
using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicManagement.API.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController, Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest input)
    {
        var result = await auth.LoginAsync(input);
        return result.Success ? Ok(result) : Unauthorized(result);
    }
    [Authorize(Roles = ClinicRoles.Admin), HttpPost("staff")]
    public async Task<IActionResult> CreateStaff(CreateStaffRequest input)
    {
        var result = await auth.CreateStaffAsync(input);
        return result.Success ? StatusCode(201, result) : BadRequest(result);
    }
    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var staff = await auth.GetStaffAsync(User.FindFirst("sub")!.Value);
        return staff is null ? Unauthorized(ApiResponse<StaffDto>.CreateFailure("Account unavailable."))
            : Ok(ApiResponse<StaffDto>.CreateSuccess(staff, "Current staff account."));
    }
    [Authorize, HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest input)
    {
        var result = await auth.ChangePasswordAsync(User.FindFirst("sub")!.Value, input);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
