using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EnglishBridge.Api.Services;

public sealed class SessionValidationService(EnglishBridgeDataContext db, IMemoryCache cache) : ISessionValidationService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    public async Task<bool> IsCurrentAsync(Guid userId, string? stamp, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(stamp))
        {
            return false;
        }

        var key = Key(userId);
        if (!cache.TryGetValue(key, out string? current))
        {
            // Un compte désactivé n'a plus de tampon valide : la valeur vide ne correspond à aucun jeton.
            current = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.IsDisabled ? string.Empty : u.SecurityStamp)
                .SingleOrDefaultAsync(ct) ?? string.Empty;
            cache.Set(key, current, CacheDuration);
        }

        return string.Equals(current, stamp, StringComparison.Ordinal);
    }

    public void Forget(Guid userId) => cache.Remove(Key(userId));

    private static string Key(Guid userId) => $"session-stamp:{userId}";
}
