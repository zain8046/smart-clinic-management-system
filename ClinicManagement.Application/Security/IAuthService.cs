using ClinicManagement.Application.Common;

namespace ClinicManagement.Application.Security;

public interface IAuthService
{
    Task<ApiResponse<LoginResult>> LoginAsync(LoginRequest input);

    Task<ApiResponse<StaffDto>> CreateStaffAsync(CreateStaffRequest input);

    Task<ApiResponse<bool>> ChangePasswordAsync(
        string userId,
        ChangePasswordRequest input);
    Task<StaffDto?> GetStaffAsync(string userId);
}