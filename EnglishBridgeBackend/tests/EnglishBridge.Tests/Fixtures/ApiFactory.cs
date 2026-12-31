using System.Net.Http.Headers;
using System.Security.Cryptography;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>
/// Application complète branchée sur la base temporaire. Ajoute les contrôleurs de test
/// de ce projet (par exemple <see cref="ThrowingTestController"/>). La clé de signature des jetons
/// et le jeton de l'IA (<c>Ai:Token</c>) sont tirés au hasard ; le jeton de l'IA est omis si
/// <paramref name="withAiToken"/> est faux. La limitation des tentatives de connexion est relevée,
/// sauf valeur donnée dans <paramref name="authAttemptsPerMinute"/>.
/// </summary>
public sealed class ApiFactory(TestDatabaseFixture database, bool withAiToken = true, int authAttemptsPerMinute = 10_000) : WebApplicationFactory<Program>
{
    public static readonly string AiToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>E-mails « envoyés » par l'application : aucun test ne passe par un vrai serveur SMTP.</summary>
    public FakeEmailService Emails { get; } = new();

    /// <summary>Dossier temporaire des images envoyées, propre à cette usine.</summary>
    public string MediaPath { get; } = Path.Combine(Path.GetTempPath(), $"englishbridge-media-{Guid.NewGuid():N}");

    /// <summary>Client qui se présente comme l'IA (en-tête <c>Authorization: Bearer</c>).</summary>
    public HttpClient CreateAiClient(string? token = null) => WithBearer(CreateClient(), token ?? AiToken);

    /// <summary>Client connecté avec un nouveau compte apprenant.</summary>
    public Task<HttpClient> CreateLearnerClientAsync() => CreateUserClientAsync(Role.Learner);

    /// <summary>Client connecté avec un nouveau compte administrateur (rôles Learner et Admin).</summary>
    public Task<HttpClient> CreateAdminClientAsync() => CreateUserClientAsync(Role.Learner, Role.Admin);

    /// <summary>Crée un compte avec ces rôles et renvoie un jeton d'accès valide pour lui.</summary>
    public async Task<(User User, string AccessToken)> CreateUserAsync(params string[] roles)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var email = AccountSamples.UniqueEmail();
        var user = new User { UserName = email, Email = email, DisplayName = "Test", CreatedAt = DateTimeOffset.UtcNow };
        var created = await users.CreateAsync(user, AccountSamples.Password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", created.Errors.Select(e => e.Code)));
        }

        await users.AddToRolesAsync(user, roles);
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateAccessToken(user, roles);
        return (user, token.Token);
    }

    public static HttpClient WithBearer(HttpClient client, string token)
    {
        ArgumentNullException.ThrowIfNull(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", database.ConnectionString);
        builder.UseSetting("Jwt:SigningKey", signingKey);
        builder.UseSetting("Media:Path", MediaPath);
        builder.UseSetting("Accounts:AuthAttemptsPerMinute", authAttemptsPerMinute.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (withAiToken)
        {
            builder.UseSetting("Ai:Token", AiToken);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            services.AddSingleton<IEmailService>(Emails);
        });
    }

    private async Task<HttpClient> CreateUserClientAsync(params string[] roles)
    {
        var (_, token) = await CreateUserAsync(roles);
        return WithBearer(CreateClient(), token);
    }
}
