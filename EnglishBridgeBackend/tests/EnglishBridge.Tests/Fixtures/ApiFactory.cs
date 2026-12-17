using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Application complète branchée sur la base temporaire. Ajoute les contrôleurs de test
/// de ce projet (par exemple <see cref="ThrowingTestController"/>). Le jeton de l'IA
/// (<c>Ai:Token</c>) est tiré au hasard à chaque exécution, sauf si <paramref name="withAiToken"/> est faux.
/// </summary>
public sealed class ApiFactory(TestDatabaseFixture database, bool withAiToken = true) : WebApplicationFactory<Program>
{
    public static readonly string AiToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>Client qui se présente comme l'IA (en-tête <c>Authorization: Bearer</c>).</summary>
    public HttpClient CreateAiClient(string? token = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token ?? AiToken);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", database.ConnectionString);
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
        if (withAiToken)
        {
            builder.UseSetting("Ai:Token", AiToken);
        }

        builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly));
    }
}
