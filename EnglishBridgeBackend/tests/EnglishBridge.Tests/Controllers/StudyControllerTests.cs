using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class StudyControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Session_FullFlow_FromPresentationToAnswer()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "I'm hungry", ct);
        var (user, token) = await factory.CreateUserAsync(Role.Learner);
        using var client = ApiFactory.WithBearer(factory.CreateClient(), token);

        (await client.PutAsJsonAsync("/api/study/focus", new { theme_id = theme.Id, level = "a1" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var session = await ReadAsync(await client.GetAsync("/api/study/session?tz=Europe/Paris", ct));
        session.GetProperty("step").GetProperty("kind").GetString().ShouldBe("present");
        session.GetProperty("step").GetProperty("item").GetProperty("theme_name").GetString().ShouldBe(theme.Name);

        session = await ReadAsync(await client.PostAsync($"/api/study/items/{item.Id}/seen?tz=Europe/Paris", null, ct));
        var card = session.GetProperty("step").GetProperty("card");
        card.GetProperty("skill").GetString().ShouldBe("recognize");
        card.GetProperty("intervals")[0].GetProperty("rating").GetString().ShouldBe("again");
        card.GetProperty("intervals")[0].GetProperty("seconds").GetInt64().ShouldBe(60);
        var cardId = card.GetProperty("id").GetGuid();

        using var answered = await client.PostAsJsonAsync($"/api/study/cards/{cardId}/answer", new { rating = "good", reps = 0, duration_ms = 3000 }, ct);
        answered.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(answered)).GetProperty("counts").GetProperty("reviewed").GetInt32().ShouldBe(1);

        using var again = await client.PostAsJsonAsync($"/api/study/cards/{cardId}/answer", new { rating = "good", reps = 0 }, ct);
        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorAsync(again)).ShouldBe(StudyErrorCodes.CardNotDue);

        using var invalid = await client.PostAsJsonAsync($"/api/study/cards/{cardId}/answer", new { rating = "perfect", reps = 1 }, ct);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var missing = await client.PostAsJsonAsync($"/api/study/cards/{cardId}/answer", new { reps = 1 }, ct);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Guid produceId;
        await using (var context = database.CreateContext())
        {
            produceId = await context.ReviewCards.Where(c => c.UserId == user.Id && c.Skill == Skill.Produce).Select(c => c.Id).SingleAsync(ct);
        }

        var check = await ReadAsync(await client.PostAsJsonAsync($"/api/study/cards/{produceId}/check", new { answer = "i am hungry" }, ct));
        check.GetProperty("correct").GetBoolean().ShouldBeTrue();
        check.GetProperty("expected").GetString().ShouldBe("I'm hungry");

        var progress = await ReadAsync(await client.GetAsync($"/api/themes/{theme.Id}/progress", ct));
        progress.GetProperty("items")[0].GetProperty("state").GetString().ShouldBe("learning");

        (await client.DeleteAsync("/api/study/focus", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Study_RequiresALearner_AndHidesOtherLearnersCards()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "bread", ct);
        var (_, ownerToken) = await factory.CreateUserAsync(Role.Learner);
        using var owner = ApiFactory.WithBearer(factory.CreateClient(), ownerToken);
        var session = await ReadAsync(await owner.PostAsync($"/api/study/items/{item.Id}/seen", null, ct));
        var cardId = session.GetProperty("step").GetProperty("card").GetProperty("id").GetGuid();

        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/api/study/session", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var ai = factory.CreateAiClient();
        (await ai.GetAsync("/api/study/session", ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var stranger = await factory.CreateLearnerClientAsync();
        using var answer = await stranger.PostAsJsonAsync($"/api/study/cards/{cardId}/answer", new { rating = "good", reps = 0 }, ct);
        answer.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ErrorAsync(answer)).ShouldBe(StudyErrorCodes.CardNotFound);
        (await stranger.PostAsync($"/api/study/items/{Guid.NewGuid()}/seen", null, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.GetAsync($"/api/themes/{Guid.NewGuid()}/progress", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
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

    private async Task<string?> ErrorAsync(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct)).RootElement.GetProperty("error_code").GetString();
}
