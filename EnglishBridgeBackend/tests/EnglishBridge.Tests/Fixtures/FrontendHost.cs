using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Application servie avec un frontend compilé factice (dossier temporaire utilisé comme <c>wwwroot</c>).
/// L'en-tête de test <see cref="RemoteHeader"/> fixe l'adresse du client vue par le serveur, pour simuler
/// un appel direct ou un appel relayé par le proxy local.
/// </summary>
public sealed class FrontendHost : IDisposable
{
    public const string RemoteHeader = "X-Test-Remote-Address";

    public const string IndexHtml = "<!doctype html><title>EnglishBridge</title>";

    private readonly ApiFactory baseFactory;

    public FrontendHost(TestDatabaseFixture database, string? knownNetworks = null)
    {
        WebRoot = Directory.CreateTempSubdirectory("englishbridge-wwwroot-").FullName;
        File.WriteAllText(Path.Combine(WebRoot, "index.html"), IndexHtml);
        File.WriteAllText(Path.Combine(WebRoot, "main-ABCD1234.js"), "console.log('ok');");
        File.WriteAllText(Path.Combine(WebRoot, "favicon.ico"), "ico");
        Directory.CreateDirectory(Path.Combine(WebRoot, "media"));
        File.WriteAllText(Path.Combine(WebRoot, "media", "font-ABCD1234.woff2"), "font");

        baseFactory = new ApiFactory(database);
        Factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseWebRoot(WebRoot);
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
