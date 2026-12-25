using ClinicManagement.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace ClinicManagement.Infrastructure.Identity;
public static class IdentitySeed
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration? config)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in ClinicRoles.All)
            if (!await roles.RoleExistsAsync(role))
                Ensure(await roles.CreateAsync(new IdentityRole(role)));
        if (config is null) return;
        var email = config["BootstrapAdmin:Email"];
        var password = config["BootstrapAdmin:Password"];
        if (email is null && password is null) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Configure both BootstrapAdmin fields or remove the section.");

        // Never reset an existing password or promote an existing account.
        if (await users.FindByEmailAsync(email) is not null) return;
        if ((await users.GetUsersInRoleAsync(ClinicRoles.Admin)).Count > 0) return;

        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var result = await auth.CreateStaffAsync(new CreateStaffRequest
        {
            Email = email, FullName = "Clinic administrator", Password = password, Role = ClinicRoles.Admin
        });
        if (!result.Success)
            throw new InvalidOperationException("Could not create the development admin. Check email and password policy.");
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
