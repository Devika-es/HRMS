using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Identity.Application.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto request);
    Task<Result<AuthResponseDto>> LoginAsync(LoginDto request);
    Task<Result<TokenDto>> RefreshTokenAsync(string token);
    Task<Result<bool>> RevokeTokenAsync(string token);
    Task<Result<bool>> LogoutAsync(string token);

    // Password Management
    Task<Result<ForgotPasswordResponseDto>> ForgotPasswordAsync(ForgotPasswordDto request);
    Task<Result<bool>> ResetPasswordAsync(ResetPasswordDto request);

    // Profile
    Task<Result<UserProfileDto>> GetCurrentUserAsync(string email);

    // User Management
    Task<Result<bool>> ActivateUserAsync(Guid userId, bool activate);

    // Role Management
    Task<Result<List<string>>> GetRolesAsync();
    Task<Result<bool>> AssignRoleAsync(Guid userId, string roleName);
}
