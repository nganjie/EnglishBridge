using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AccountControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.Clone();
    }

    private static string AccessToken(JsonElement body) => body.GetProperty("data").GetProperty("access_token").GetString()!;

    private Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email)
        => client.PostAsJsonAsync("/api/account/register", new { email, display_name = "Alex", password = AccountSamples.Password, starting_level = "a2" }, ct);

    [Theory]
    [InlineData("/api/admin/domains")]
    [InlineData("/api/admin/items")]
    [InlineData("/api/admin/review")]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/audit-log")]
    public async Task AdminRoutes_401Anonymous_403Learner_403Ai_200Admin(string url)
    {
        using var anonymous = factory.CreateClient();
        using var learner = await factory.CreateLearnerClientAsync();
        using var ai = factory.CreateAiClient();
        using var admin = await factory.CreateAdminClientAsync();

        using var noAuth = await anonymous.GetAsync(url, ct);
        noAuth.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await BodyAsync(noAuth, ct)).GetProperty("error_code").GetString().ShouldBe("auth.unauthenticated");
        using var asLearner = await learner.GetAsync(url, ct);
        asLearner.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await BodyAsync(asLearner, ct)).GetProperty("error_code").GetString().ShouldBe("auth.forbidden");
        (await ai.GetAsync(url, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.GetAsync(url, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LearningRoutes_RequireAnAccount_AndRefuseTheAi()
    {
        using var anonymous = factory.CreateClient();
        using var ai = factory.CreateAiClient();
        using var learner = await factory.CreateLearnerClientAsync();

        (await anonymous.GetAsync("/api/domains", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ai.GetAsync("/api/domains", ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await learner.GetAsync("/api/domains", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await anonymous.GetAsync("/api/health", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task TokenSignedWithAnotherKey_IsRefused()
    {
        var (user, _) = await factory.CreateUserAsync(Role.Learner);
        var otherKey = Options.Create(AccountSamples.Jwt(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))).Value);
        var forged = new TokenService(otherKey, TimeProvider.System)
            .CreateAccessToken(user, [Role.Learner, Role.Admin]);
        using var client = ApiFactory.WithBearer(factory.CreateClient(), forged.Token);

        using var response = await client.GetAsync("/api/account/me", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await BodyAsync(response, ct)).GetProperty("error_code").GetString().ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task TokenWithOutdatedStamp_IsRefused()
    {
        var (user, token) = await factory.CreateUserAsync(Role.Learner);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            await users.UpdateSecurityStampAsync((await users.FindByIdAsync(user.Id.ToString()))!);
        }

        using var client = ApiFactory.WithBearer(factory.CreateClient(), token);

        (await client.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_Me_Refresh_WithoutAnyCookie()
    {
        using var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();

        using var registered = await RegisterAsync(client, email);
        registered.StatusCode.ShouldBe(HttpStatusCode.Created);
        registered.Headers.Contains("Set-Cookie").ShouldBeFalse();
        var body = await BodyAsync(registered, ct);
        body.GetProperty("data").GetProperty("profile").GetProperty("starting_level").GetString().ShouldBe("a2");

        using var authed = ApiFactory.WithBearer(factory.CreateClient(), AccessToken(body));
        using var me = await authed.GetAsync("/api/account/me", ct);
        (await BodyAsync(me, ct)).GetProperty("data").GetProperty("email").GetString().ShouldBe(email);

        using var refreshed = await authed.PostAsync("/api/account/refresh", null, ct);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
        refreshed.Headers.Contains("Set-Cookie").ShouldBeFalse();
        var renewed = AccessToken(await BodyAsync(refreshed, ct));
        renewed.ShouldNotBe(AccessToken(body));
        using var renewedClient = ApiFactory.WithBearer(factory.CreateClient(), renewed);
        (await renewedClient.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/account/refresh", null, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_InvalidatesTheToken()
    {
        using var client = factory.CreateClient();
        using var registered = await RegisterAsync(client, AccountSamples.UniqueEmail());
        using var authed = ApiFactory.WithBearer(factory.CreateClient(), AccessToken(await BodyAsync(registered, ct)));

        using var logout = await authed.PostAsync("/api/account/logout", null, ct);

        logout.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await authed.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await authed.PostAsync("/api/account/refresh", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_ErrorStatuses()
    {
        using var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();
        (await RegisterAsync(client, email)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await RegisterAsync(client, email)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await client.PostAsJsonAsync("/api/account/login", new { email, password = "wrong-password" }, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostAsJsonAsync("/api/account/register", new { email = AccountSamples.UniqueEmail(), display_name = "A", password = "short" }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangePassword_ReturnsNewToken_AndRefusesOldOne()
    {
        using var client = factory.CreateClient();
        using var registered = await RegisterAsync(client, AccountSamples.UniqueEmail());
        using var authed = ApiFactory.WithBearer(factory.CreateClient(), AccessToken(await BodyAsync(registered, ct)));

        using var changed = await authed.PutAsJsonAsync("/api/account/password", new { current_password = AccountSamples.Password, new_password = "a-brand-new-secret" }, ct);

        changed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await authed.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var renewed = ApiFactory.WithBearer(factory.CreateClient(), AccessToken(await BodyAsync(changed, ct)));
        (await renewed.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminUsers_ResetPassword_And_LastAdminGuard()
    {
        var (admin, adminToken) = await factory.CreateUserAsync(Role.Learner, Role.Admin);
        var (learner, _) = await factory.CreateUserAsync(Role.Learner);
        using var client = ApiFactory.WithBearer(factory.CreateClient(), adminToken);

        using var reset = await client.PostAsync($"/api/admin/users/{learner.Id}/reset-password", null, ct);
        using var self = await client.PutAsJsonAsync($"/api/admin/users/{admin.Id}/admin", new { is_admin = false }, ct);
        using var unknown = await client.PutAsJsonAsync($"/api/admin/users/{Guid.NewGuid()}/disabled", new { is_disabled = true }, ct);

        reset.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(reset, ct)).GetProperty("data").GetProperty("temporary_password").GetString()!.Length.ShouldBe(14);
        self.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Login_IsRateLimitedPerAddress()
    {
        using var limited = new ApiFactory(database, authAttemptsPerMinute: 3);
        using var client = limited.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            using var response = await client.PostAsJsonAsync("/api/account/login", new { email = AccountSamples.UniqueEmail(), password = "wrong-password" }, ct);
            statuses.Add(response.StatusCode);
        }

        statuses.ShouldBe([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests]);
    }

    public void Dispose() => factory.Dispose();
}
