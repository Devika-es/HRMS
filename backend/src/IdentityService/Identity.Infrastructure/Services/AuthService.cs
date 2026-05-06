using HRMS.Shared.Constants;
using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Identity.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly ITokenService _tokenService;
    private readonly IdentityDbContext _db;

    public AuthService(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        RoleManager<Role> roleManager,
        ITokenService tokenService,
        IdentityDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _tokenService = tokenService;
        _db = db;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto request)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
            return Result<AuthResponseDto>.ReturnFailure("Email already exists.");

        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            LockoutEnabled = true
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Result<AuthResponseDto>.ReturnFailure("Registration failed.", result.Errors.Select(e => e.Description).ToArray());

        if (!await _roleManager.RoleExistsAsync(Roles.Candidate))
            return Result<AuthResponseDto>.ReturnFailure("Candidate role is not configured.");

        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Candidate);
        if (!roleResult.Succeeded)
            return Result<AuthResponseDto>.ReturnFailure(
                "Registration failed while assigning the Candidate role.",
                roleResult.Errors.Select(e => e.Description).ToArray());

        return await LoginAsync(new LoginDto(request.Email, request.Password));
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto request)
    {
        // Support login via email OR phone number
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null && !request.Email.Contains('@'))
        {
            // Treat the identifier as a phone number
            user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.PhoneNumber == request.Email && !u.IsDeleted);
        }

        if (user == null || user.IsDeleted)
            return Result<AuthResponseDto>.ReturnFailure("Invalid credentials.");

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, true);
        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
                return Result<AuthResponseDto>.ReturnFailure("Account is locked due to multiple failed attempts.");
            return Result<AuthResponseDto>.ReturnFailure("Invalid credentials.");
        }

        return await GenerateAuthResponse(user);
    }

    private async Task<Result<AuthResponseDto>> GenerateAuthResponse(User user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);

        // ── Token rotation: revoke all existing active tokens before issuing new one ──
        // This prevents token accumulation and ensures only 1 active session per user.
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync();

        foreach (var old in activeTokens)
        {
            old.RevokedAt = DateTime.UtcNow;
            old.ReasonRevoked = "Superseded by new login";
        }

        var refreshToken = _tokenService.GenerateRefreshToken();
        refreshToken.UserId = user.Id;

        await _db.RefreshTokens.AddAsync(refreshToken);
        await _db.SaveChangesAsync();

        var tokenDto = new TokenDto(accessToken, refreshToken.Token, refreshToken.Expires);

        var response = new AuthResponseDto(
            user.Id,
            user.Email!,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            roles.ToArray(),
            tokenDto
        );

        return Result<AuthResponseDto>.ReturnSuccess(response);
    }

    public async Task<Result<TokenDto>> RefreshTokenAsync(string token)
    {
        var existingToken = await _db.RefreshTokens
            .IgnoreQueryFilters()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == token);

        if (existingToken == null)
            return Result<TokenDto>.ReturnFailure("Invalid refresh token.");

        // ── Reuse detection: if token is already revoked, revoke ALL user tokens ──
        // This indicates a possible token theft — treat as a security incident.
        if (existingToken.RevokedAt != null)
        {
            var allUserTokens = await _db.RefreshTokens
                .Where(t => t.UserId == existingToken.UserId && t.RevokedAt == null)
                .ToListAsync();
            foreach (var t in allUserTokens)
            {
                t.RevokedAt = DateTime.UtcNow;
                t.ReasonRevoked = "Security: revoked token reuse detected";
            }
            await _db.SaveChangesAsync();
            return Result<TokenDto>.ReturnFailure("Session expired. Please log in again.");
        }

        if (existingToken.IsExpired)
            return Result<TokenDto>.ReturnFailure("Refresh token has expired. Please log in again.");

        var user = existingToken.User;
        if (user == null || user.IsDeleted)
            return Result<TokenDto>.ReturnFailure("User account is not active.");

        // Rotate — revoke old, issue new
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        newRefreshToken.UserId = user.Id;

        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.ReplacedByToken = newRefreshToken.Token;
        existingToken.ReasonRevoked = "Replaced by new token";

        await _db.RefreshTokens.AddAsync(newRefreshToken);
        await _db.SaveChangesAsync();

        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _tokenService.GenerateAccessToken(user, roles);

        return Result<TokenDto>.ReturnSuccess(
            new TokenDto(newAccessToken, newRefreshToken.Token, newRefreshToken.Expires));
    }

    public async Task<Result<bool>> RevokeTokenAsync(string token)
    {
        var existingToken = await _db.RefreshTokens
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Token == token);

        if (existingToken == null)
            return Result<bool>.ReturnFailure("Invalid refresh token.");

        if (!existingToken.IsActive)
            return Result<bool>.ReturnFailure("Token is already revoked or expired.");

        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.ReasonRevoked = "Revoked by user";
        await _db.SaveChangesAsync();

        return Result<bool>.ReturnSuccess(true);
    }

    public async Task<Result<bool>> LogoutAsync(string token)
    {
        return await RevokeTokenAsync(token);
    }

    // Password Management — SRS 8.1
    public async Task<Result<ForgotPasswordResponseDto>> ForgotPasswordAsync(ForgotPasswordDto request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null) 
            return Result<ForgotPasswordResponseDto>.ReturnFailure("User not found.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        
        return Result<ForgotPasswordResponseDto>.ReturnSuccess(new ForgotPasswordResponseDto(user.Email!, token), "Password reset link generated.");
    }

    public async Task<Result<bool>> ResetPasswordAsync(ResetPasswordDto request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null) return Result<bool>.ReturnFailure("Invalid request.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (result.Succeeded)
            return Result<bool>.ReturnSuccess(true, "Password reset successful.");

        return Result<bool>.ReturnFailure("Password reset failed.", result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<Result<UserProfileDto>> GetCurrentUserAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return Result<UserProfileDto>.ReturnFailure("User not found.");

        var roles = await _userManager.GetRolesAsync(user);

        return Result<UserProfileDto>.ReturnSuccess(new UserProfileDto(
            user.Id,
            user.Email!,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            roles.ToArray()
        ));
    }

    public async Task<Result<bool>> ActivateUserAsync(Guid userId, bool activate)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return Result<bool>.ReturnFailure("User not found.");

        user.IsDeleted = !activate;
        await _userManager.UpdateAsync(user);

        return Result<bool>.ReturnSuccess(true, $"User {(activate ? "activated" : "deactivated")} successfully.");
    }

    public async Task<Result<List<string>>> GetRolesAsync()
    {
        var roles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        return Result<List<string>>.ReturnSuccess(roles);
    }

    public async Task<Result<bool>> AssignRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return Result<bool>.ReturnFailure("User not found.");

        if (!await _roleManager.RoleExistsAsync(roleName))
            return Result<bool>.ReturnFailure("Role does not exist.");

        // Remove all existing roles before assigning the new one
        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Any())
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

        var result = await _userManager.AddToRoleAsync(user, roleName);
        if (result.Succeeded)
            return Result<bool>.ReturnSuccess(true, "Role assigned successfully.");

        return Result<bool>.ReturnFailure("Failed to assign role.", result.Errors.Select(e => e.Description).ToArray());
    }
}
