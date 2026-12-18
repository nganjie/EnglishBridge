using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Application dont l'en-tête de test <see cref="RemoteHeader"/> fixe l'adresse du client vue par le serveur,
/// pour simuler un appel direct ou un appel relayé par le proxy local. Un dossier temporaire sert de
/// <c>wwwroot</c> (avec un <c>index.html</c>) pour vérifier que l'API ne sert aucun fichier.
/// </summary>
public sealed class ProxyHost : IDisposable
{
    public const string RemoteHeader = "X-Test-Remote-Address";

    private readonly ApiFactory baseFactory;

    public ProxyHost(TestDatabaseFixture database, string? knownNetworks = null, string? corsOrigin = null, string? environment = null)
    {
        WebRoot = Directory.CreateTempSubdirectory("englishbridge-wwwroot-").FullName;
        File.WriteAllText(Path.Combine(WebRoot, "index.html"), "<!doctype html>");

        baseFactory = new ApiFactory(database);
        Factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseWebRoot(WebRoot);
            if (environment is not null)
            {
                builder.UseEnvironment(environment);
            }

            if (corsOrigin is not null)
            {
                builder.UseSetting("Cors:Origins:0", corsOrigin);
            }

            if (knownNetworks is not null)
            {
                builder.UseSetting("ReverseProxy:KnownNetworks:0", knownNetworks);
            }

            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, RemoteAddressFilter>());
        });
    }

    public string WebRoot { get; }

    public WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
        Directory.Delete(WebRoot, recursive: true);
    }

    private sealed class RemoteAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(RemoteHeader, out var value))
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(value.ToString());
                }

                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
