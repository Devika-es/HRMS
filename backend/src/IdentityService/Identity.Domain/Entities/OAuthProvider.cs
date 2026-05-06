using System;

namespace Identity.Domain.Entities;

public class OAuthProvider
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Provider { get; set; } = string.Empty; // Google, Facebook
    public string ProviderKey { get; set; } = string.Empty; // External Account ID
    
    public virtual User User { get; set; } = null!;
}
