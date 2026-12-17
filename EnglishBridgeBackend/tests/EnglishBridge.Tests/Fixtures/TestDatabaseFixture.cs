using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Crée une base temporaire « englishbridge_test_&lt;id&gt; » sur l'instance PostgreSQL existante,
/// y applique les migrations, puis la supprime en fin d'exécution (docs/TESTING.md).
/// La connexion d'administration vient de ConnectionStrings:Tests (variable d'environnement
/// ConnectionStrings__Tests ou user-secrets du projet de tests).
/// </summary>
public sealed class TestDatabaseFixture : IAsyncLifetime
{
    private readonly string adminConnectionString;
    private readonly string databaseName = $"englishbridge_test_{Guid.NewGuid():N}";

    public TestDatabaseFixture()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        adminConnectionString = configuration.GetConnectionString("Tests")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Tests est absente. Définir la variable d'environnement ConnectionStrings__Tests " +
                "ou lancer : dotnet user-secrets set \"ConnectionStrings:Tests\" \"Host=localhost;Database=postgres;Username=...;Password=...\" " +
                "--project tests/EnglishBridge.Tests");

        var defaultConnectionString = configuration.GetConnectionString("Default");
        if (string.Equals(adminConnectionString, defaultConnectionString, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Tests ne doit pas être identique à ConnectionStrings:Default : " +
                "les tests créent et suppriment des bases.");
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
    }

    /// <summary>Connexion à la base temporaire de cette exécution.</summary>
    public string ConnectionString { get; }

    public EnglishBridgeDataContext CreateContext(IAuditActorAccessor? actor = null, TimeProvider? clock = null)
        => new(
            new DbContextOptionsBuilder<EnglishBridgeDataContext>()
                .UseNpgsql(ConnectionString)
                .UseSnakeCaseNamingConvention()
                .Options,
            actor,
            clock);

    public async ValueTask InitializeAsync()
    {
        await using (var connection = new NpgsqlConnection(adminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class DatabaseTestGroup : ICollectionFixture<TestDatabaseFixture>
{
    public const string Name = "Database";
}
