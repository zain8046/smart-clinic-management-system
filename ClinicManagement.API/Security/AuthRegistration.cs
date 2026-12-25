using System.Threading.RateLimiting;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Security;
using ClinicManagement.Infrastructure.Identity;
using ClinicManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace ClinicManagement.API.Security;

public static class AuthRegistration
{
    public static IServiceCollection AddClinicAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new();
        byte[] keyBytes;
        try
        {
            keyBytes = Convert.FromBase64String(settings.Key ?? "");
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Jwt:Key must be Base64.");
        }
        if (string.IsNullOrWhiteSpace(settings.Issuer) || string.IsNullOrWhiteSpace(settings.Audience))
            throw new InvalidOperationException("Configure Jwt:Issuer and Jwt:Audience.");
        if (keyBytes.Length < 32 || settings.Minutes is < 1 or > 60)
            throw new InvalidOperationException("Set Jwt:Key (at least 32 random bytes) and a valid lifetime.");
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<ClinicDbContext>()
          .AddSignInManager().AddDefaultTokenProviders();
        services.AddScoped<IAuthService, AuthService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.IncludeErrorDetails = false;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = settings.Issuer,
                ValidateAudience = true, ValidAudience = settings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero,
                NameClaimType = "name", RoleClaimType = "role",
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                    var id = context.Principal?.FindFirst("sub")?.Value;
                    var user = id is null ? null : await users.FindByIdAsync(id);
                    if (user is null || await users.IsLockedOutAsync(user) ||
                        context.Principal?.FindFirst("stamp")?.Value != await users.GetSecurityStampAsync(user))
                    { context.Fail("Account is no longer valid."); return; }
                    var actual = (await users.GetRolesAsync(user)).OrderBy(x => x).ToArray();
                    var claimed = context.Principal!.FindAll("role").Select(c => c.Value).OrderBy(x => x).ToArray();
                    if (!actual.SequenceEqual(claimed)) context.Fail("Roles changed. Sign in again.");
                },
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = 401;
                    context.Response.Headers.WWWAuthenticate = "Bearer";
                    await context.Response.WriteAsJsonAsync(ApiResponse<object>.CreateFailure("Sign in again to continue."));
                },
                OnForbidden = context =>
                {
                    context.Response.StatusCode = 403;
                    return context.Response.WriteAsJsonAsync(ApiResponse<object>.CreateFailure("Your role cannot perform this action."));
                }
            };
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.OnRejected = (context, cancellation) =>
                new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse<object>.CreateFailure("Too many login attempts. Try again in a minute."), cancellation));
            options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
        return services;
    }
}
