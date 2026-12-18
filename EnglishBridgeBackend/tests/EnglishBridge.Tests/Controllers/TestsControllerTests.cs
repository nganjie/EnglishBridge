using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class TestsControllerTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ThemeTest_FullFlow()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "aunt", ct);
        var (user, token) = await factory.CreateUserAsync(Role.Learner);
        var (_, strangerToken) = await factory.CreateUserAsync(Role.Learner);
        using var client = ApiFactory.WithBearer(factory.CreateClient(), token);
        using var stranger = ApiFactory.WithBearer(factory.CreateClient(), strangerToken);

        using var closed = await client.PostAsJsonAsync($"/api/themes/{theme.Id}/test", new { level = "a1" }, ct);
        closed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await client.PostAsync($"/api/study/items/{item.Id}/seen", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var status = await ReadAsync(await client.GetAsync($"/api/themes/{theme.Id}/test?level=a1", ct));
        status.GetProperty("available").GetBoolean().ShouldBeTrue();

        var attempt = await ReadAsync(await client.PostAsJsonAsync($"/api/themes/{theme.Id}/test", new { level = "a1" }, ct));
        var id = attempt.GetProperty("id").GetGuid();
        var question = attempt.GetProperty("questions")[0];
        question.TryGetProperty("answers", out _).ShouldBeFalse();
        // QCM « que veut dire » s'il y a assez d'autres éléments A1 en base, sinon « comment dit-on ».
        var choice = question.GetProperty("format").GetString() == "choice";
        var answer = choice ? "traduction" : "Aunt";

        (await client.PutAsJsonAsync($"/api/tests/{id}/answers/0", new { answer }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.PutAsJsonAsync($"/api/tests/{id}/answers/9", new { answer = "x" }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await stranger.GetAsync($"/api/tests/{id}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var result = await ReadAsync(await client.PostAsync($"/api/tests/{id}/finish", null, ct));
        result.GetProperty("score").GetInt32().ShouldBe(100);
        result.GetProperty("results")[0].GetProperty("expected").GetString().ShouldBe(choice ? "traduction" : "aunt");
        using var twice = await client.PostAsync($"/api/tests/{id}/finish", null, ct);
        twice.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorAsync(twice)).ShouldBe(TestErrorCodes.AlreadyFinished);

        await using var context = database.CreateContext();
        (await context.TestResults.CountAsync(r => r.UserId == user.Id, ct)).ShouldBe(1);
    }

    [Fact]
    public async Task QuizAndLessonRoutes()
    {
        var (_, token) = await factory.CreateUserAsync(Role.Learner);
        using var client = ApiFactory.WithBearer(factory.CreateClient(), token);

        using var quiz = await client.PostAsync("/api/study/quiz?tz=Europe/Paris", null, ct);
        var skipped = await ReadAsync(await client.PostAsync("/api/study/quiz/skip?tz=Europe/Paris", null, ct));
        using var lesson = await client.PostAsync($"/api/study/lessons/{Guid.NewGuid()}/seen", null, ct);
        using var exercises = await client.GetAsync($"/api/lessons/{Guid.NewGuid()}/exercises", ct);
        using var check = await client.PostAsJsonAsync($"/api/exercises/{Guid.NewGuid()}/check", new { answer = "x" }, ct);

        quiz.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        skipped.GetProperty("step").GetProperty("kind").GetString().ShouldNotBeNull();
        lesson.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        exercises.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        check.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ai_CannotTakeTests()
    {
        using var ai = factory.CreateAiClient();

        using var response = await ai.GetAsync($"/api/tests/{Guid.NewGuid()}", ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(ct));
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return json.RootElement.GetProperty("data").Clone();
        }
    }

    private async Task<string?> ErrorAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("error_code").GetString();
    }

    public void Dispose() => factory.Dispose();
}
