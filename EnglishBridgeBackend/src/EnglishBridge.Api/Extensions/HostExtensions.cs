using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Extensions;

public static class HostExtensions
{
    /// <summary>
    /// Au démarrage : applique les migrations si « Database:MigrateOnStartup » est vrai (développement),
    /// puis crée les données initiales et donne le rôle Admin aux comptes de « Accounts:AdminEmails ». Rien n'est fait dans l'environnement « Testing », où chaque
    /// test prépare ses propres données.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            await scope.ServiceProvider.GetRequiredService<EnglishBridgeDataContext>().Database.MigrateAsync();
        }

        await scope.ServiceProvider.GetRequiredService<IContentSeedService>().SeedAsync(CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<IAdminBootstrapService>().ApplyConfiguredAdminsAsync(CancellationToken.None);
    }
}
