using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed partial class AdminBootstrapService(
    EnglishBridgeDataContext db,
    UserManager<User> users,
    IOptions<AccountOptions> options,
    ILogger<AdminBootstrapService> logger) : IAdminBootstrapService
{
    /// <summary>
    /// Identifiant qui attribuait les écritures humaines avant les comptes. Ses lignes du journal
    /// sont réattribuées au premier administrateur (spec comptes, C8).
    /// </summary>
    public static readonly Guid LegacyOwnerId = Guid.Parse("00000000-0000-7000-8000-000000000001");

    public async Task ApplyConfiguredAdminsAsync(CancellationToken ct)
    {
        var emails = ConfiguredEmails();
        if (emails.Count == 0)
        {
            LogNoConfiguredAdmin(logger);
            return;
        }

        foreach (var email in emails)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is not null)
            {
                await PromoteAsync(user, ct);
            }
        }
    }

    public async Task<bool> PromoteIfConfiguredAsync(User user, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.Email is null || !ConfiguredEmails().Contains(user.Email))
        {
            return false;
        }

        await PromoteAsync(user, ct);
        return true;
    }

    private HashSet<string> ConfiguredEmails()
        => new(options.Value.AdminEmails.Where(e => !string.IsNullOrWhiteSpace(e)).Select(e => e.Trim()), StringComparer.OrdinalIgnoreCase);

    private async Task PromoteAsync(User user, CancellationToken ct)
    {
        if (!await users.IsInRoleAsync(user, Role.Admin))
        {
            await users.AddToRoleAsync(user, Role.Admin);
            LogPromoted(logger, user.Id);
        }

        await db.AuditLog
            .Where(e => e.ActorType == ActorType.User && e.ActorId == LegacyOwnerId)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.ActorId, user.Id), ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Accounts:AdminEmails est vide : aucun administrateur n'est désigné par la configuration.")]
    private static partial void LogNoConfiguredAdmin(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Rôle Admin donné au compte {UserId} par la configuration.")]
    private static partial void LogPromoted(ILogger logger, Guid userId);
}
