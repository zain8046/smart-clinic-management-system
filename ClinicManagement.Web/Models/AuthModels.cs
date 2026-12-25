using System.ComponentModel.DataAnnotations;
namespace ClinicManagement.Web.Models;
public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public class CreateStaffRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10)]
    public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "";
}
public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10)]
    public string NewPassword { get; set; } = "";
}
public record StaffDto(string Id, string Email, string FullName, string[] Roles);
public record LoginResult(string AccessToken, DateTime ExpiresAtUtc, StaffDto Staff);
