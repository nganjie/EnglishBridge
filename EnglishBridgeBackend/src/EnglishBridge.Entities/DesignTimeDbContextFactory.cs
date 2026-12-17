using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnglishBridge.Entities;

/// <summary>
/// Utilisée uniquement par les commandes « dotnet ef ». La chaîne de connexion vient de la
/// variable d'environnement ConnectionStrings__Default, jamais d'un fichier versionné.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EnglishBridgeDataContext>
{
    public EnglishBridgeDataContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException(
                "Définir la variable d'environnement ConnectionStrings__Default avant d'utiliser dotnet ef.");

        var options = new DbContextOptionsBuilder<EnglishBridgeDataContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new EnglishBridgeDataContext(options);
    }
}
