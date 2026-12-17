using System.Net;
using EnglishBridge.Mcp.Services;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Mcp;

public sealed class EnglishBridgeApiClientTests : IDisposable
{
    private readonly FakeApiHandler handler = new();
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private EnglishBridgeApiClient Client() => new(handler.CreateClient());

    [Fact]
    public async Task Post_SendsBearerAndSnakeCaseBody_AndReturnsData()
    {
        handler.ResponseJson = """{"success":true,"data":{"created":1}}""";

        var data = await Client().PostAsync(
            "/ai/themes/abc/items",
            new AddItemsRequest(CefrLevel.B1, [new NewItemRequest(ItemType.GrammarRule, "by heart", "par cœur", null, null, [])]),
            ct);

        handler.LastRequest!.RequestUri!.ToString().ShouldBe("http://api.test/api/ai/themes/abc/items");
        handler.LastRequest.Headers.Authorization!.ToString().ShouldBe("Bearer secret");
        handler.LastBody.ShouldNotBeNull().ShouldContain("\"level\":\"b1\"");
        handler.LastBody.ShouldContain("\"type\":\"grammar_rule\"");
        data.GetProperty("created").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Refusal_KeepsErrorCodeAndWholeEnvelope()
    {
        handler.Status = HttpStatusCode.Conflict;
        handler.ResponseJson = """{"success":false,"error_code":"content.duplicate","data":{"id":"x","status":"rejected"}}""";

        var error = await Should.ThrowAsync<ApiCallException>(() => Client().PostAsync("/ai/lessons", new { }, ct));

        error.ErrorCode.ShouldBe("content.duplicate");
        error.Message.ShouldContain("409");
        error.Message.ShouldContain("\"status\":\"rejected\"");
    }

    [Fact]
    public async Task Unreachable_IsApiUnavailable_WithoutTechnicalDetails()
    {
        handler.Throw = new HttpRequestException("Connection refused (localhost:5224)");

        var error = await Should.ThrowAsync<ApiCallException>(() => Client().GetAsync("/ai/catalog", ct));

        error.ErrorCode.ShouldBe(ApiCallException.UnavailableCode);
        error.Message.ShouldNotContain("5224");
    }

    [Fact]
    public async Task NonJsonResponse_IsApiUnavailable()
    {
        handler.Status = HttpStatusCode.BadGateway;
        handler.ResponseJson = "<html>bad gateway</html>";

        var error = await Should.ThrowAsync<ApiCallException>(() => Client().DeleteAsync("/ai/items/1", ct));

        error.ErrorCode.ShouldBe(ApiCallException.UnavailableCode);
    }

    public void Dispose() => handler.Dispose();
}
