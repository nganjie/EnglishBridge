using System.Security.Cryptography;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Services de comptes câblés comme dans l'API (<see cref="ServiceCollectionExtensions.AddEnglishBridgeAccounts"/>),
/// sur la base temporaire. Les tests d'une même collection s'exécutent l'un après l'autre.
/// </summary>
public sealed class AccountHost : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly AsyncServiceScope scope;

    public AccountHost(TestDatabaseFixture database, TimeProvider? clock = null, params string[] adminEmails)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        };
        for (var i = 0; i < adminEmails.Length; i++)
        {
            settings[$"Accounts:AdminEmails:{i}"] = adminEmails[i];
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(clock ?? TimeProvider.System);
        services.AddDbContext<EnglishBridgeDataContext>(o => o.UseNpgsql(database.ConnectionString).UseSnakeCaseNamingConvention());
        services.AddEnglishBridgeAccounts(configuration);
        provider = services.BuildServiceProvider();
        scope = provider.CreateAsyncScope();
    }

    public T Get<T>() where T : notnull => scope.ServiceProvider.GetRequiredService<T>();

    /// <summary>Retire le rôle Admin à tous les comptes : un test peut alors raisonner sur « le dernier admin ».</summary>
    public async Task RemoveAllAdminsAsync()
    {
        var users = Get<UserManager<User>>();
        foreach (var admin in await users.GetUsersInRoleAsync(Role.Admin))
        {
            await users.RemoveFromRoleAsync(admin, Role.Admin);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }
}
