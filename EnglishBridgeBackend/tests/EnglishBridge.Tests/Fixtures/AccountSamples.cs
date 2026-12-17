using EnglishBridge.Api.Extensions;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Comptes et réglages de jetons pour les tests.</summary>
public static class AccountSamples
{
    public const string Password = "correct-horse-battery";

    public static IOptions<JwtOptions> Jwt(string? signingKey = null) => Options.Create(new JwtOptions
    {
        SigningKey = signingKey ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    });

    public static string UniqueEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@example.test";

    /// <summary>Compte enregistré directement en base (sans mot de passe), pour les tests de jetons.</summary>
    public static async Task<User> CreateUserAsync(EnglishBridgeDataContext context, CancellationToken ct)
    {
        var email = UniqueEmail();
        var user = new User
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Alex",
            CreatedAt = DateTimeOffset.UtcNow,
        };
        context.Users.Add(user);
        await context.SaveChangesAsync(ct);
        return user;
    }
}
