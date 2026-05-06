using Identity.Domain.Entities;
using System.Collections.Generic;

namespace Identity.Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(User user, IList<string> roles);
    RefreshToken GenerateRefreshToken();
}
