using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Application.Security;

// Represents the login information sent from Web to API.
public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
// Represents the information required to create a new staff account.
public sealed class CreateStaffRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 10)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;
}
// Represents the information required to change an existing password.
public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 10)]
    public string NewPassword { get; set; } = string.Empty;
}
// Represents safe staff information returned by the API.
// It deliberately excludes passwords and other sensitive Identity data.
public sealed record StaffDto(
    string Id,
    string Email,
    string FullName,
    string[] Roles
);
// Represents the successful login response returned by the API.
public sealed record LoginResult(
    string AccessToken,
    DateTime ExpiresAtUtc,
    StaffDto Staff
);