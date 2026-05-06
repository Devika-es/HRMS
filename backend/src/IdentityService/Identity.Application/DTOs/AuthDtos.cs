using System;
using System.Collections.Generic;

namespace Identity.Application.DTOs;

public record LoginDto(string Email, string Password);

public record RegisterDto(string Email, string Password, string FirstName, string LastName, string? PhoneNumber = null);

public record TokenDto(string AccessToken, string RefreshToken, DateTime RefreshTokenExpires);

public record AuthResponseDto(Guid Id, string Email, string FirstName, string LastName, string? PhoneNumber, string[] Roles, TokenDto? Token);

// New DTOs for SRS compliance
public record LogoutRequest(string RefreshToken);

public record ForgotPasswordDto(string Email);

/// <summary>
/// Contains the ASP.NET Identity password-reset token.
/// In production this would be delivered via email; returned here for dev/testing.
/// </summary>
public record ForgotPasswordResponseDto(string Email, string ResetToken);

public record ResetPasswordDto(string Email, string Token, string NewPassword);

public record UserProfileDto(Guid Id, string Email, string FirstName, string LastName, string? PhoneNumber, string[] Roles);
