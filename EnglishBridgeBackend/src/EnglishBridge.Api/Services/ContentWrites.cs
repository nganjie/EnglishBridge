using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EnglishBridge.Api.Services;

/// <summary>Écriture d'un contenu : contrôle de version et traduction des conflits de la base.</summary>
internal static class ContentWrites
{
    public enum Outcome
    {
        Saved,
        ConcurrentUpdate,
        UniqueViolation,
    }

    /// <summary>La modification n'est acceptée que si la ligne a encore la version lue par l'appelant.</summary>
    public static void ExpectVersion(this EnglishBridgeDataContext db, ContentEntity entity, uint version)
        => db.Entry(entity).Property(e => e.Version).OriginalValue = version;

    public static async Task<Outcome> TrySaveAsync(this EnglishBridgeDataContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Outcome.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return Outcome.ConcurrentUpdate;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Deux écritures simultanées ont passé la vérification du service : l'index unique tranche.
            db.ChangeTracker.Clear();
            return Outcome.UniqueViolation;
        }
    }
}
