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

    private static string RefreshCookie(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith("eb_refresh=", StringComparison.Ordinal));
        return header[..header.IndexOf(';', StringComparison.Ordinal)];
    }

    private static HttpRequestMessage CookieRequest(string url, string? cookie, bool requestedWith = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (requestedWith)
        {
            request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        }

        return request;
    }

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
        await using var scope = factory.Services.CreateAsyncScope();
        var forged = new TokenService(scope.ServiceProvider.GetRequiredService<EnglishBridge.Entities.EnglishBridgeDataContext>(), otherKey, TimeProvider.System)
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
    public async Task Register_Me_Refresh_Logout()
    {
        using var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();

        using var registered = await RegisterAsync(client, email);
        registered.StatusCode.ShouldBe(HttpStatusCode.Created);
        var session = (await BodyAsync(registered, ct)).GetProperty("data");
        session.GetProperty("profile").GetProperty("starting_level").GetString().ShouldBe("a2");
        var cookie = RefreshCookie(registered);

        using var authed = ApiFactory.WithBearer(factory.CreateClient(), session.GetProperty("access_token").GetString()!);
        using var me = await authed.GetAsync("/api/account/me", ct);
        (await BodyAsync(me, ct)).GetProperty("data").GetProperty("email").GetString().ShouldBe(email);

        using var refreshed = await client.SendAsync(CookieRequest("/api/account/refresh", cookie), ct);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(refreshed, ct)).GetProperty("data").GetProperty("access_token").GetString().ShouldNotBeNullOrEmpty();
        var rotated = RefreshCookie(refreshed);
        rotated.ShouldNotBe(cookie);

        using var replay = await client.SendAsync(CookieRequest("/api/account/refresh", cookie), ct);
        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await BodyAsync(replay, ct)).GetProperty("error_code").GetString().ShouldBe("account.invalid_refresh_token");
        (await client.SendAsync(CookieRequest("/api/account/refresh", rotated), ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesAndClearsTheCookie()
    {
        using var client = factory.CreateClient();
        using var registered = await RegisterAsync(client, AccountSamples.UniqueEmail());
        var cookie = RefreshCookie(registered);

        using var logout = await client.SendAsync(CookieRequest("/api/account/logout", cookie), ct);

        logout.StatusCode.ShouldBe(HttpStatusCode.OK);
        logout.Headers.GetValues("Set-Cookie").Single().ShouldContain("expires=Thu, 01 Jan 1970", Case.Insensitive);
        (await client.SendAsync(CookieRequest("/api/account/refresh", cookie), ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshCookie_IsHttpOnlyStrictAndScoped()
    {
        using var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();
        await RegisterAsync(client, email);

        using var remembered = await client.PostAsJsonAsync("/api/account/login", new { email, password = AccountSamples.Password, remember_me = true }, ct);
        using var browserSession = await client.PostAsJsonAsync("/api/account/login", new { email, password = AccountSamples.Password, remember_me = false }, ct);

        var header = remembered.Headers.GetValues("Set-Cookie").Single();
        header.ShouldContain("httponly", Case.Insensitive);
        header.ShouldContain("secure", Case.Insensitive);
        header.ShouldContain("samesite=strict", Case.Insensitive);
        header.ShouldContain("path=/api/account", Case.Insensitive);
        header.ShouldContain("expires=", Case.Insensitive);
        browserSession.Headers.GetValues("Set-Cookie").Single().ShouldNotContain("expires=", Case.Insensitive);
    }

    [Theory]
    [InlineData("/api/account/refresh")]
    [InlineData("/api/account/logout")]
    public async Task CookieRoutes_WithoutRequestedWith_Return400(string url)
    {
        using var client = factory.CreateClient();
        using var registered = await RegisterAsync(client, AccountSamples.UniqueEmail());

        using var response = await client.SendAsync(CookieRequest(url, RefreshCookie(registered), requestedWith: false), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await BodyAsync(response, ct)).GetProperty("error_code").GetString().ShouldBe("auth.missing_requested_with");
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
    public async Task ChangePassword_KeepsRememberMe_AndRefusesOldAccessToken()
    {
        using var client = factory.CreateClient();
        using var registered = await RegisterAsync(client, AccountSamples.UniqueEmail());
        var token = (await BodyAsync(registered, ct)).GetProperty("data").GetProperty("access_token").GetString()!;
        using var authed = ApiFactory.WithBearer(factory.CreateClient(), token);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/account/password")
        {
            Content = JsonContent.Create(new { current_password = AccountSamples.Password, new_password = "a-brand-new-secret" }),
        };
        request.Headers.Add("Cookie", RefreshCookie(registered));

        using var changed = await authed.SendAsync(request, ct);

        changed.StatusCode.ShouldBe(HttpStatusCode.OK);
        changed.Headers.GetValues("Set-Cookie").Single().ShouldContain("expires=", Case.Insensitive);
        (await authed.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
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
