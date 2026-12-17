using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AdminItemsControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static object Body(Guid themeId, string english) => new
    {
        theme_id = themeId,
        level = "a1",
        type = "word",
        english,
        french = "cuillère",
        examples = new[] { new { english = "A spoon.", french = "Une cuillère." } },
    };

    [Fact]
    public async Task Create_Returns201InSnakeCase_ThenDuplicate409WithExisting()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = await factory.CreateAdminClientAsync();

        using var created = await client.PostAsJsonAsync("/api/admin/items", Body(theme.Id, "spoon"), ct);
        using var duplicate = await client.PostAsJsonAsync("/api/admin/items", Body(theme.Id, "Spoon"), ct);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync(ct));
        var data = json.RootElement.GetProperty("data");
        data.GetProperty("status").GetString().ShouldBe("validated");
        data.GetProperty("level").GetString().ShouldBe("a1");
        data.GetProperty("examples")[0].GetProperty("english").GetString().ShouldBe("A spoon.");

        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var conflict = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync(ct));
        conflict.RootElement.GetProperty("error_code").GetString().ShouldBe("content.duplicate");
        conflict.RootElement.GetProperty("data").GetProperty("id").GetGuid().ShouldBe(data.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Create_UnknownLevel_Returns400()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.PostAsJsonAsync("/api/admin/items", new { theme_id = theme.Id, level = "z9", type = "word" }, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_AcceptsSnakeCaseEnumFilters_AndRejectsUnknown()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "pending", ct, Models.Content.ContentStatus.PendingReview);
        using var client = await factory.CreateAdminClientAsync();

        using var ok = await client.GetAsync(new Uri($"/api/admin/items?theme_id={theme.Id}&status=pending_review&type=word&level=a1", UriKind.Relative), ct);
        using var bad = await client.GetAsync(new Uri("/api/admin/items?status=maybe", UriKind.Relative), ct);

        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await ok.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("data").GetProperty("meta").GetProperty("total").GetInt32().ShouldBe(1);
        bad.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LearnerItems_UnknownTheme_Returns404()
    {
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.GetAsync(new Uri($"/api/themes/{Guid.NewGuid()}/items?level=a1", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    public void Dispose() => factory.Dispose();
}
