using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>Requêtes partagées par <see cref="LevelService"/>, la session du jour et le tableau de bord.</summary>
internal static class LevelGates
{
    /// <summary>Niveaux validés par un test de niveau réussi.</summary>
    public static async Task<IReadOnlySet<CefrLevel>> ValidatedLevelsAsync(EnglishBridgeDataContext db, Guid userId, CancellationToken ct)
        => (await db.TestResults.AsNoTracking()
                .Where(r => r.UserId == userId && r.Kind == TestKind.Level && r.Passed && r.CompletedAt != null && r.Level != null)
                .Select(r => r.Level!.Value)
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet();

    /// <summary>Niveau travaillé (rédaction, conversations) : le premier niveau non validé au-dessus du niveau de départ.</summary>
    public static async Task<CefrLevel> WorkingLevelAsync(EnglishBridgeDataContext db, Guid userId, CancellationToken ct)
    {
        var gate = await GateAsync(db, userId, ct);
        if (gate.Frontier is { } frontier)
        {
            return frontier;
        }

        var validated = await ValidatedLevelsAsync(db, userId, ct);
        var highest = validated.Count > 0 ? validated.Max() : gate.Start;
        return highest >= gate.Start ? highest : gate.Start;
    }

    /// <summary>Porte de la session : niveau de départ, et premier niveau à contenu non validé au-dessus (P5, P9).</summary>
    public static async Task<LevelGate> GateAsync(EnglishBridgeDataContext db, Guid userId, CancellationToken ct)
    {
        var start = await db.Users.Where(u => u.Id == userId).Select(u => u.StartingLevel).FirstAsync(ct);
        var validated = await ValidatedLevelsAsync(db, userId, ct);
        var withContent = await db.Items.AsNoTracking()
            .Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive)
            .Select(i => i.Level)
            .Distinct()
            .ToListAsync(ct);
        var frontier = withContent.Where(l => l >= start && !validated.Contains(l)).Order().Cast<CefrLevel?>().FirstOrDefault();
        return new LevelGate(start, frontier);
    }
}
