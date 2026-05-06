using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using BCrypt.Net;

namespace Identity.Infrastructure.Services;

/// <summary>
/// Custom password hasher using BCrypt as per SRS 5.2 requirements (cost factor 12).
/// </summary>
public class BcryptPasswordHasher : IPasswordHasher<User>
{
    private const int WorkFactor = 12;

    public string HashPassword(User user, string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
    {
        if (BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword))
        {
            return PasswordVerificationResult.Success;
        }
        return PasswordVerificationResult.Failed;
    }
}
