using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishBridge.Api.Services;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed partial class PasswordResetTests(TestDatabaseFixture database) : IDisposable
{
    private const string NewPassword = "a-fresh-new-secret";

    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    public void Dispose() => factory.Dispose();

    [GeneratedRegex(@"/reinitialiser-mot-de-passe\?token=([A-Za-z0-9_-]+)")]
    private static partial Regex LinkPattern();

    private async Task<(HttpClient Client, string Email, string AccessToken)> RegisterAsync()
    {
        var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();
        using var registered = await client.PostAsJsonAsync("/api/account/register", new { email, display_name = "Alex", password = AccountSamples.Password }, ct);
        using var json = JsonDocument.Parse(await registered.Content.ReadAsStringAsync(ct));
        return (client, email, json.RootElement.GetProperty("data").GetProperty("access_token").GetString()!);
    }

    private string TokenSentTo(string email)
        => LinkPattern().Match(factory.Emails.Sent.Last(m => m.Recipient == email).Body).Groups[1].Value;

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("error_code").GetString();
    }

    [Fact]
    public async Task Forgot_ThenReset_ChangesThePassword_ClosesSessions_AndConsumesTheLink()
    {
        var (client, email, accessToken) = await RegisterAsync();
        using var session = ApiFactory.WithBearer(factory.CreateClient(), accessToken);

        using var asked = await client.PostAsJsonAsync("/api/account/forgot-password", new { email = email.ToUpperInvariant() }, ct);
        var token = TokenSentTo(email);
        using var weak = await client.PostAsJsonAsync("/api/account/reset-password", new { token, new_password = "short" }, ct);
        using var reset = await client.PostAsJsonAsync("/api/account/reset-password", new { token, new_password = NewPassword }, ct);
        using var reused = await client.PostAsJsonAsync("/api/account/reset-password", new { token, new_password = NewPassword + "2" }, ct);
        using var oldLogin = await client.PostAsJsonAsync("/api/account/login", new { email, password = AccountSamples.Password }, ct);
        using var newLogin = await client.PostAsJsonAsync("/api/account/login", new { email, password = NewPassword }, ct);

        asked.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Emails.Sent.Last(m => m.Recipient == email).Body.ShouldContain("http://localhost:4200/reinitialiser-mot-de-passe?token=");
        weak.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ErrorCodeAsync(weak, ct)).ShouldBe("account.weak_password");
        reset.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ErrorCodeAsync(reused, ct)).ShouldBe("account.invalid_reset_link");
        oldLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        newLogin.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await session.GetAsync("/api/account/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Forgot_AnswersTheSame_ForAnUnknownAddress_AndSendsNothing()
    {
        using var client = factory.CreateClient();
        var email = AccountSamples.UniqueEmail();

        using var response = await client.PostAsJsonAsync("/api/account/forgot-password", new { email }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Emails.Sent.ShouldNotContain(m => m.Recipient == email);
    }

    [Fact]
    public async Task Forgot_SendsOneEmail_WithinTheResendDelay()
    {
        var (client, email, _) = await RegisterAsync();

        (await client.PostAsJsonAsync("/api/account/forgot-password", new { email }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.PostAsJsonAsync("/api/account/forgot-password", new { email }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        factory.Emails.Sent.Count(m => m.Recipient == email).ShouldBe(1);
    }

    [Fact]
    public async Task Reset_RefusesAnExpiredLink()
    {
        var (client, email, _) = await RegisterAsync();
        await client.PostAsJsonAsync("/api/account/forgot-password", new { email }, ct);
        var token = TokenSentTo(email);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            await context.PasswordResetTokens
                .Where(t => t.ExpiresAt > DateTimeOffset.UtcNow && t.UsedAt == null && t.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-1))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), ct);
        }

        using var reset = await client.PostAsJsonAsync("/api/account/reset-password", new { token, new_password = NewPassword }, ct);

        reset.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ErrorCodeAsync(reset, ct)).ShouldBe("account.invalid_reset_link");
    }

    [Fact]
    public async Task Forgot_Says503_WhenEmailIsNotConfigured()
    {
        factory.Emails.IsConfigured = false;
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/account/forgot-password", new { email = AccountSamples.UniqueEmail() }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await ErrorCodeAsync(response, ct)).ShouldBe("account.email_unavailable");
        PasswordResetService.LinkLifetime.ShouldBe(TimeSpan.FromHours(1));
    }
}
