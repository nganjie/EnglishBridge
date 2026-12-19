using System.Net;
using System.Text.Json;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace EnglishBridge.Tests.Mcp;

[Collection(DatabaseTestGroup.Name)]
public sealed class McpServerTests : IDisposable
{
    private readonly TestDatabaseFixture database;
    private static readonly string[] Aunt = ["aunt"];
    private static readonly string[] Hello = ["Hello"];

    private readonly ApiFactory api;
    private readonly McpFactory mcp;
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    public McpServerTests(TestDatabaseFixture database)
    {
        this.database = database;
        api = new ApiFactory(database);
        mcp = new McpFactory(api);
    }

    private static string Text(CallToolResult result)
        => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    [Theory]
    [InlineData(null)]
    [InlineData("Bearer wrong")]
    public async Task Http_WithoutValidAccessToken_Returns401WithChallenge(string? authorization)
    {
        using var client = mcp.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = new StringContent("{}") };
        if (authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        using var response = await client.SendAsync(request, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().ShouldStartWith("Bearer");
    }

    [Fact]
    public void Http_WithoutConfiguredAccessToken_RefusesToStart()
    {
        using var unconfigured = new McpFactory(api, accessToken: string.Empty);

        var error = Should.Throw<InvalidOperationException>(() => unconfigured.CreateClient());

        error.Message.ShouldContain("Mcp:AccessToken");
    }

    [Fact]
    public async Task ListTools_ExposesContentTools_WithAnnotations()
    {
        await using var client = await mcp.ConnectAsync(ct);

        var tools = await client.ListToolsAsync(cancellationToken: ct);

        tools.Select(t => t.Name).ShouldBe(
        [
            "get_catalog", "get_theme_content", "search_items", "list_frequent_mistakes",
            "create_domain", "update_domain", "delete_domain", "reorder_domains",
            "create_theme", "update_theme", "delete_theme", "reorder_themes",
            "add_items", "update_item", "delete_item",
            "add_lesson", "update_lesson", "delete_lesson",
            "add_exercises", "list_exercises", "update_exercise", "delete_exercise",
            "import_content",
            "list_resources", "add_resource", "update_resource", "delete_resource", "list_saved_words",
            "get_editorial_guide", "get_coverage", "list_rejections",
        ], ignoreOrder: true);
        tools.Single(t => t.Name == "delete_item").ProtocolTool.Annotations!.DestructiveHint.ShouldBe(true);
        tools.Single(t => t.Name == "get_catalog").ProtocolTool.Annotations!.ReadOnlyHint.ShouldBe(true);
        var addItems = tools.Single(t => t.Name == "add_items").JsonSchema.GetRawText();
        addItems.ShouldContain("\"theme_id\"");
        addItems.ShouldContain("\"a1\"");
        client.ServerInstructions.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task AddExercises_ThroughMcp_ReportsEachExercise()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var client = await mcp.ConnectAsync(ct);

        var result = await client.CallToolAsync("add_exercises", new Dictionary<string, object?>
        {
            ["theme_id"] = theme.Id,
            ["level"] = "a1",
            ["exercises"] = new object[]
            {
                new { type = "fill_blank", prompt = "She is my ___.", answers = Aunt },
                new { type = "fill_blank", prompt = "She is my ___.", answers = Aunt },
                new { type = "reorder", prompt = "Bonjour.", answers = Hello },
            },
        }, cancellationToken: ct);

        result.IsError.ShouldNotBe(true, Text(result));
        using var report = JsonDocument.Parse(Text(result));
        (report.RootElement.GetProperty("created").GetInt32(), report.RootElement.GetProperty("duplicates").GetInt32(), report.RootElement.GetProperty("invalid").GetInt32())
            .ShouldBe((1, 1, 1));
        await using var context = database.CreateContext(TestActor.Admin);
        (await context.Exercises.SingleAsync(e => e.ThemeId == theme.Id, ct)).Status.ShouldBe(ContentStatus.PendingReview);
    }

    [Fact]
    public async Task AddItems_ThroughMcp_CreatesPendingContentAsAi()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var client = await mcp.ConnectAsync(ct);

        var result = await client.CallToolAsync("add_items", new Dictionary<string, object?>
        {
            ["theme_id"] = theme.Id,
            ["level"] = "a2",
            ["items"] = new[]
            {
                new { type = "expression", english = "to look forward to", french = "avoir hâte de", examples = new[] { new { english = "I look forward to it.", french = "J'ai hâte." } } },
            },
        }, cancellationToken: ct);

        result.IsError.ShouldNotBe(true, Text(result));
        using var report = JsonDocument.Parse(Text(result));
        report.RootElement.GetProperty("created").GetInt32().ShouldBe(1);
        await using var context = database.CreateContext(TestActor.Admin);
        var item = await context.Items.SingleAsync(i => i.ThemeId == theme.Id, ct);
        (item.Status, item.Source, item.Level).ShouldBe((ContentStatus.PendingReview, ContentSource.Ai, CefrLevel.A2));
    }

    [Fact]
    public async Task UpdateItem_ExposesOptionalAudioFields()
    {
        await using var client = await mcp.ConnectAsync(ct);

        var tools = await client.ListToolsAsync(cancellationToken: ct);

        using var schema = JsonDocument.Parse(tools.Single(t => t.Name == "update_item").JsonSchema.GetRawText());
        var properties = schema.RootElement.GetProperty("properties");
        properties.TryGetProperty("human_audio_url", out _).ShouldBeTrue();
        properties.TryGetProperty("pronunciation_check_needed", out _).ShouldBeTrue();
        var required = schema.RootElement.GetProperty("required").EnumerateArray().Select(r => r.GetString()).ToList();
        required.ShouldNotContain("human_audio_url");
        required.ShouldNotContain("pronunciation_check_needed");
    }

    [Fact]
    public async Task AddItems_WithAudioOutsideWikimedia_ReportsInvalidLine()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var client = await mcp.ConnectAsync(ct);

        var result = await client.CallToolAsync("add_items", new Dictionary<string, object?>
        {
            ["theme_id"] = theme.Id,
            ["level"] = "a1",
            ["items"] = new[]
            {
                new { type = "word", english = "niece", french = "nièce", human_audio_url = "https://example.com/niece.ogg", examples = new[] { new { english = "My niece is six.", french = "Ma nièce a six ans." } } },
            },
        }, cancellationToken: ct);

        using var report = JsonDocument.Parse(Text(result));
        report.RootElement.GetProperty("invalid").GetInt32().ShouldBe(1);
        report.RootElement.GetProperty("results")[0].GetProperty("details").GetProperty("human_audio_url").GetString().ShouldBe("invalid");
    }

    [Fact]
    public async Task ApiRefusal_IsReturnedAsToolError_WithCode()
    {
        await using var client = await mcp.ConnectAsync(ct);

        var result = await client.CallToolAsync("get_theme_content", new Dictionary<string, object?> { ["theme_id"] = Guid.NewGuid() }, cancellationToken: ct);

        result.IsError.ShouldBe(true);
        Text(result).ShouldContain("content.not_found");
    }

    public void Dispose()
    {
        mcp.Dispose();
        api.Dispose();
    }

    [Fact]
    public async Task EditorialGuide_IsServedAsToolResourceAndPrompts()
    {
        await using var client = await mcp.ConnectAsync(ct);

        var guide = Text(await client.CallToolAsync("get_editorial_guide", new Dictionary<string, object?>(), cancellationToken: ct));
        var resource = await client.ReadResourceAsync("englishbridge://guides/charte-editoriale", cancellationToken: ct);
        var prompts = await client.ListPromptsAsync(cancellationToken: ct);
        var fillLevel = await client.GetPromptAsync("fill_level", new Dictionary<string, object?> { ["level"] = "a1" }, cancellationToken: ct);

        guide.ShouldContain("# Charte éditoriale d'EnglishBridge");
        guide.ShouldContain("English Vocabulary Profile");
        resource.Contents.OfType<TextResourceContents>().Single().Text.ShouldBe(guide);
        prompts.Select(p => p.Name).ShouldBe(["fill_level", "fill_theme", "cover_mistakes", "add_saved_words"], ignoreOrder: true);
        fillLevel.Messages.Single().Content.ShouldBeOfType<TextContentBlock>().Text.ShouldContain("get_coverage for level a1");
    }

    [Fact]
    public async Task Coverage_ThroughMcp_ListsTheThemeAtTheLevel()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "coverage", ct);
        await using var client = await mcp.ConnectAsync(ct);

        var result = await client.CallToolAsync("get_coverage", new Dictionary<string, object?> { ["level"] = "a1" }, cancellationToken: ct);

        result.IsError.ShouldNotBe(true, Text(result));
        using var coverage = JsonDocument.Parse(Text(result));
        var row = coverage.RootElement.EnumerateArray().Single(t => t.GetProperty("theme_id").GetGuid() == theme.Id);
        row.GetProperty("items").GetInt32().ShouldBe(1);
        row.GetProperty("missing").GetArrayLength().ShouldBe(4);
    }
}
