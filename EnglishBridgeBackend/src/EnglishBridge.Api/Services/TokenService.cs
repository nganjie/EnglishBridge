using System.Linq.Expressions;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnglishBridge.Api.Services;

public sealed class TokenService(EnglishBridgeDataContext db, IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    /// <summary>Nom affiché de l'utilisateur dans le jeton d'accès.</summary>
    public const string NameClaim = AuthClaims.Name;

    /// <summary>Tampon de sécurité : un jeton dont le tampon ne correspond plus au compte est refusé.</summary>
    public const string StampClaim = AuthClaims.Stamp;

    public const string RoleClaim = AuthClaims.Role;

    private readonly JwtOptions settings = options.Value;

    /// <summary>Clé de signature HMAC-SHA256 tirée de la configuration (partagée avec la validation des jetons).</summary>
    public static SymmetricSecurityKey SigningKey(JwtOptions settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
    }

    public AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roles)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(roles);

        var now = clock.GetUtcNow();
        var expiresAt = now.Add(settings.AccessTokenLifetime);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(NameClaim, user.DisplayName),
            new(StampClaim, user.SecurityStamp ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        claims.AddRange(roles.Select(r => new Claim(RoleClaim, r)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256),
        });
        return new AccessToken(token, expiresAt);
    }

    public async Task<IssuedRefreshToken> IssueRefreshTokenAsync(Guid userId, bool persistent, Guid? familyId, CancellationToken ct)
    {
        var issued = Add(userId, persistent, familyId ?? Guid.CreateVersion7());
        await db.SaveChangesAsync(ct);
        return issued;
    }

    public async Task<RotationResult> RotateAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await FindAsync(refreshToken, ct);
        var now = clock.GetUtcNow();
        if (stored is null || stored.RevokedAt is not null || stored.ExpiresAt <= now)
        {
            return RotationResult.Refused;
        }

        if (stored.ConsumedAt is not null)
        {
            // Jeton rejoué : il a peut-être été volé. Toute la lignée est révoquée.
            await RevokeAsync(t => t.FamilyId == stored.FamilyId, ct);
            return RotationResult.Refused;
        }

        stored.ConsumedAt = now;
        var issued = Add(stored.UserId, stored.Persistent, stored.FamilyId);
        await db.SaveChangesAsync(ct);
        return new RotationResult(stored.UserId, issued);
    }

    public async Task RevokeFamilyAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await FindAsync(refreshToken, ct);
        if (stored is not null)
        {
            await RevokeAsync(t => t.FamilyId == stored.FamilyId, ct);
        }
    }

    public Task RevokeAllAsync(Guid userId, CancellationToken ct) => RevokeAsync(t => t.UserId == userId, ct);

    private IssuedRefreshToken Add(Guid userId, bool persistent, Guid familyId)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow();
        var expiresAt = now.Add(settings.RefreshTokenLifetime);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(token),
            FamilyId = familyId,
            Persistent = persistent,
            CreatedAt = now,
            ExpiresAt = expiresAt,
        });
        return new IssuedRefreshToken(token, expiresAt, persistent);
    }

    private Task<RefreshToken?> FindAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Task.FromResult<RefreshToken?>(null);
        }

        var hash = Hash(refreshToken);
        return db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
    }

    private async Task RevokeAsync(Expression<Func<RefreshToken, bool>> scope, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var tokens = await db.RefreshTokens.Where(scope).Where(t => t.RevokedAt == null).ToListAsync(ct);
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsPersistentAsync(string? refreshToken, CancellationToken ct)
        => !string.IsNullOrEmpty(refreshToken) && (await FindAsync(refreshToken, ct))?.Persistent == true;

    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
