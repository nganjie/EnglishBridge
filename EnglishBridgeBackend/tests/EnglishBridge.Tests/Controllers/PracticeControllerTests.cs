using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class PracticeControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Practice_FullFlow_FromAMistakeToItsRevision()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "bread", ct);
        using var client = await factory.CreateLearnerClientAsync();

        var session = await ReadAsync(await client.PostAsync($"/api/study/items/{item.Id}/seen", null, ct));
        var card = session.GetProperty("step").GetProperty("card");
        await ReadAsync(await client.PostAsJsonAsync($"/api/study/cards/{card.GetProperty("id").GetGuid()}/answer", new { rating = "again", reps = 0 }, ct));

        var options = await ReadAsync(await client.GetAsync("/api/practice/options", ct));
        options.GetProperty("mistakes").GetInt32().ShouldBe(1);
        options.GetProperty("themes")[0].GetProperty("theme_id").GetGuid().ShouldBe(theme.Id);
        options.GetProperty("themes")[0].GetProperty("level").GetString().ShouldBe("a1");
        options.GetProperty("levels")[0].GetProperty("items").GetInt32().ShouldBe(1);

        var mistakes = await ReadAsync(await client.PostAsJsonAsync("/api/practice/sessions", new { scope = "mistakes" }, ct));
        var first = mistakes.GetProperty("cards")[0];
        first.GetProperty("item").GetProperty("english").GetString().ShouldBe("bread");
        var cardId = first.GetProperty("card").GetProperty("id").GetGuid();
        var reps = first.GetProperty("card").GetProperty("reps").GetInt32();

        var answer = await ReadAsync(await client.PostAsJsonAsync($"/api/practice/cards/{cardId}/answer", new { rating = "good", reps }, ct));
        answer.GetProperty("state").GetString().ShouldNotBeNull();

        using var twice = await client.PostAsJsonAsync($"/api/practice/cards/{cardId}/answer", new { rating = "good", reps }, ct);
        twice.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var theme1 = await ReadAsync(await client.PostAsJsonAsync("/api/practice/sessions", new { scope = "theme", theme_id = theme.Id, level = "a1" }, ct));
        theme1.GetProperty("cards").GetArrayLength().ShouldBe(4);
        (await ReadAsync(await client.GetAsync("/api/practice/options", ct))).GetProperty("mistakes").GetInt32().ShouldBe(0);

        using var invalid = await client.PostAsJsonAsync("/api/practice/sessions", new { scope = "level" }, ct);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Practice_RequiresALearner_AndHidesOtherLearnersCards()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "salt", ct);
        using var owner = await factory.CreateLearnerClientAsync();
        var session = await ReadAsync(await owner.PostAsync($"/api/study/items/{item.Id}/seen", null, ct));
        var cardId = session.GetProperty("step").GetProperty("card").GetProperty("id").GetGuid();

        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/api/practice/options", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var ai = factory.CreateAiClient();
        (await ai.GetAsync("/api/practice/options", ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var stranger = await factory.CreateLearnerClientAsync();
        using var answer = await stranger.PostAsJsonAsync($"/api/practice/cards/{cardId}/answer", new { rating = "good", reps = 0 }, ct);
        answer.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var empty = await ReadAsync(await stranger.PostAsJsonAsync("/api/practice/sessions", new { scope = "theme", theme_id = theme.Id, level = "a1" }, ct));
        empty.GetProperty("cards").GetArrayLength().ShouldBe(0);
    }

    public void Dispose() => factory.Dispose();

    private async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            response.IsSuccessStatusCode.ShouldBeTrue(body);
            return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
        }
    }
}
