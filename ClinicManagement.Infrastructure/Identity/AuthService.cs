using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;

using ClinicManagement.Application.Common;
using ClinicManagement.Application.Security;
using ClinicManagement.Infrastructure.Persistence;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClinicManagement.Infrastructure.Identity;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ClinicDbContext db,
    IOptions<JwtSettings> jwtOptions) : IAuthService
{
    // Store dependencies provided by Dependency Injection.
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly ClinicDbContext _db = db;

    // Read JWT configuration.
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;


    public async Task<ApiResponse<LoginResult>> LoginAsync(
        LoginRequest input)
    {
        // Find staff account using email.
        var user = await _userManager.FindByEmailAsync(input.Email);

        if (user is null)
        {
            return ApiResponse<LoginResult>.CreateFailure(
                "Invalid email or password.");
        }

        // Verify password and count failed attempts for lockout.
        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            input.Password,
            true);

        if (!result.Succeeded)
        {
            return ApiResponse<LoginResult>.CreateFailure(
                "Invalid email or password.");
        }

        // Retrieve roles assigned to this staff member.
        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Count == 0)
        {
            return ApiResponse<LoginResult>.CreateFailure(
                "Your account has no assigned role.");
        }

        // Prepare safe staff information.
        var staff = new StaffDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            roles.ToArray());

        // Calculate token expiration time.
        var expires = DateTime.UtcNow.AddMinutes(
            _jwtSettings.Minutes);

        // Prepare claims that will be included in the JWT.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            new("name", user.FullName),

            new(
                "stamp",
                await _userManager.GetSecurityStampAsync(user))
        };

        // Add the user's roles as JWT claims.
        claims.AddRange(
            roles.Select(role => new Claim("role", role)));

        // Convert Base64 secret into a signing key.
        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(_jwtSettings.Key));

        // Select JWT signing algorithm.
        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        // Create the signed JWT.
        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials);

        // Convert JWT object into a token string.
        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(token);

        // Return successful login response.
        return ApiResponse<LoginResult>.CreateSuccess(
            new LoginResult(
                accessToken,
                expires,
                staff),
            "Login successful.");
    }


    public async Task<ApiResponse<StaffDto>> CreateStaffAsync(
        CreateStaffRequest input)
    {
        // Validate requested role before starting transaction.
        var role = input.Role.Trim();

        if (!ClinicRoles.All.Contains(role))
        {
            return ApiResponse<StaffDto>.CreateFailure(
                "Invalid staff role.");
        }

        // Start a database transaction.
        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        // Prepare new staff account.
        var user = new ApplicationUser
        {
            UserName = input.Email.Trim(),
            Email = input.Email.Trim(),
            FullName = input.FullName.Trim(),
            LockoutEnabled = true
        };

        // Create account. Identity validates and hashes password.
        var result = await _userManager.CreateAsync(
            user,
            input.Password);

        if (!result.Succeeded)
        {
            return ApiResponse<StaffDto>.CreateFailure(
                "Unable to create staff account.",
                result.Errors
                    .Select(error => error.Description)
                    .ToArray());
        }

        // Assign role to newly created account.
        var roleResult = await _userManager.AddToRoleAsync(
            user,
            role);

        if (!roleResult.Succeeded)
        {
            return ApiResponse<StaffDto>.CreateFailure(
                "Account created, but role assignment failed.",
                roleResult.Errors
                    .Select(error => error.Description)
                    .ToArray());
        }

        // Save both operations as one completed transaction.
        await transaction.CommitAsync();

        // Return safe staff information.
        return ApiResponse<StaffDto>.CreateSuccess(
            new StaffDto(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                [role]),
            "Staff account created successfully.");
    }


    public async Task<ApiResponse<bool>> ChangePasswordAsync(
        string userId,
        ChangePasswordRequest input)
    {
        // Find staff account using its ID.
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            return ApiResponse<bool>.CreateFailure(
                "Staff account not found.");
        }

        // Identity verifies current password,
        // validates new password and stores its hash.
        var result = await _userManager.ChangePasswordAsync(
            user,
            input.CurrentPassword,
            input.NewPassword);

        if (!result.Succeeded)
        {
            return ApiResponse<bool>.CreateFailure(
                "Password change failed.",
                result.Errors
                    .Select(error => error.Description)
                    .ToArray());
        }

        return ApiResponse<bool>.CreateSuccess(
            true,
            "Password changed successfully.");
    }


    public async Task<StaffDto?> GetStaffAsync(string userId)
    {
        // Find staff account using its ID.
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            return null;
        }

        // Retrieve assigned roles.
        var roles = await _userManager.GetRolesAsync(user);

        // Return safe staff information.
        return new StaffDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            roles.ToArray());
    }
}