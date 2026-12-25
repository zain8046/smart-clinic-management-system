using Microsoft.AspNetCore.Identity;

namespace ClinicManagement.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}