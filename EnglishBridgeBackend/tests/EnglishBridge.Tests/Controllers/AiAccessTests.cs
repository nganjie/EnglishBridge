using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Models;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AiAccessTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.Clone();
    }

    [Fact]
    public async Task AdminCutsAiAccess_AiGets403_ThenRestores()
    {
        using var admin = await factory.CreateAdminClientAsync();
        using var ai = factory.CreateAiClient();
        try
        {
            (await BodyAsync(await admin.GetAsync("/api/admin/settings", ct), ct))
                .GetProperty("data").GetProperty("ai_access_enabled").GetBoolean().ShouldBeTrue();

            using var cut = await admin.PutAsJsonAsync("/api/admin/settings/ai-access", new { enabled = false }, ct);
            cut.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await BodyAsync(cut, ct)).GetProperty("data").GetProperty("ai_access_enabled").GetBoolean().ShouldBeFalse();

            using var refused = await ai.GetAsync("/api/ai/catalog", ct);
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await BodyAsync(refused, ct)).GetProperty("error_code").GetString().ShouldBe(AuthErrorCodes.AiDisabled);

            using var restore = await admin.PutAsJsonAsync("/api/admin/settings/ai-access", new { enabled = true }, ct);
            restore.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ai.GetAsync("/api/ai/catalog", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            await admin.PutAsJsonAsync("/api/admin/settings/ai-access", new { enabled = true }, ct);
        }
    }

    [Fact]
    public async Task OnlyAdmin_ChangesAiAccess_AndRequestNeedsAValue()
    {
        using var learner = await factory.CreateLearnerClientAsync();
        using var ai = factory.CreateAiClient();
        using var admin = await factory.CreateAdminClientAsync();

        (await learner.PutAsJsonAsync("/api/admin/settings/ai-access", new { enabled = false }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ai.PutAsJsonAsync("/api/admin/settings/ai-access", new { enabled = false }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PutAsJsonAsync("/api/admin/settings/ai-access", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PublicSettings_NeedNoLogin()
    {
        using var anonymous = factory.CreateClient();
        using var response = await anonymous.GetAsync("/api/settings", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(response, ct)).GetProperty("data").GetProperty("default_accent").GetString().ShouldBe("en-GB");
    }

    public void Dispose() => factory.Dispose();
}
