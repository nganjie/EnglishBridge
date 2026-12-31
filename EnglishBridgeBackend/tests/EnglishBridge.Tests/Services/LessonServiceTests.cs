using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class LessonServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static SaveLessonRequest Request(Guid themeId, string title, CefrLevel level = CefrLevel.A1, uint? version = null)
        => new(
            themeId,
            level,
            title,
            "Use my, your, his, her before a noun.",
            "My, your, his, her se placent devant le nom.",
            "Possessive adjectives agree with the owner, not with the thing owned.",
            "L'adjectif possessif s'accorde avec le possesseur, pas avec l'objet.",
            [new BilingualText("Her brother is tall.", "Son frère est grand.")],
            [new BilingualText("His mother (not *her mother* for a man's mother).", "Sa mère (à lui).")],
            version);

    [Fact]
    public async Task Create_ByOwnerThenByAi_SetsStatusFromActor()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var mine = await new LessonService(context, TestActor.Admin).CreateAsync(Request(theme.Id, "Possessive adjectives"), ct);
        var ai = await new LessonService(context, TestActor.Ai).CreateAsync(Request(theme.Id, "Object pronouns"), ct);

        mine.Data!.Status.ShouldBe(ContentStatus.Validated);
        mine.Data.Pitfalls.Count.ShouldBe(1);
        ai.Data!.Status.ShouldBe(ContentStatus.PendingReview);
        ai.Data.Source.ShouldBe(ContentSource.Ai);
    }

    [Fact]
    public async Task Create_TitleTakenAtSameLevelOnly()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new LessonService(context, TestActor.Admin);
        await service.CreateAsync(Request(theme.Id, "Present simple"), ct);

        (await service.CreateAsync(Request(theme.Id, "present SIMPLE"), ct)).ErrorCode.ShouldBe(ContentErrorCodes.NameTaken);
        (await service.CreateAsync(Request(theme.Id, "Present simple", CefrLevel.A2), ct)).Success.ShouldBeTrue();
    }

    [Fact]
    public async Task Create_WithoutExample_IsInvalid()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new LessonService(context, TestActor.Admin).CreateAsync(Request(theme.Id, "Articles") with { Examples = [] }, ct);

        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!.Keys.ShouldBe(["examples"]);
    }

    [Fact]
    public async Task UpdateAndDelete()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new LessonService(context, TestActor.Admin);
        var lesson = (await service.CreateAsync(Request(theme.Id, "Past simple"), ct)).Data!;

        var updated = await service.UpdateAsync(lesson.Id, Request(theme.Id, "Past simple: regular verbs", version: lesson.Version), ct);
        (await service.DeleteAsync(lesson.Id, ct)).Success.ShouldBeTrue();

        updated.Data!.Title.ShouldBe("Past simple: regular verbs");
        (await service.GetAsync(lesson.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
    }

    [Fact]
    public async Task ValidatedForTheme_HidesPending()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        await new LessonService(context, TestActor.Admin).CreateAsync(Request(theme.Id, "Mine"), ct);
        await new LessonService(context, TestActor.Ai).CreateAsync(Request(theme.Id, "From AI"), ct);

        var visible = (await new LessonService(context, TestActor.Admin).GetValidatedForThemeAsync(theme.Id, null, ct)).Data!;
        var all = (await new LessonService(context, TestActor.Admin).ListAsync(theme.Id, CefrLevel.A1, ct)).Data!;

        visible.Select(l => l.Title).ShouldBe(["Mine"]);
        all.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData("/api/media/0123456789abcdef0123456789abcdef.webp", null, null)]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/1/15/Red_Apple.jpg", "Jane Doe, CC BY 2.0", null)]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/1/15/Red_Apple.jpg", null, "image_credit")]
    [InlineData("/api/media/../secret.png", null, "image_url")]
    [InlineData("https://example.com/kitchen.jpg", "Jane Doe, CC0", "image_url")]
    public async Task Create_AcceptsAnUploadedOrWikimediaImage(string url, string? credit, string? fieldInError)
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new LessonService(context, TestActor.Admin).CreateAsync(
            Request(theme.Id, "Kitchen words") with { ImageUrl = url, ImageCredit = credit }, ct);

        if (fieldInError is null)
        {
            (result.Data!.ImageUrl, result.Data.ImageCredit).ShouldBe((url, credit));
        }
        else
        {
            result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!.ShouldContainKey(fieldInError);
        }
    }
}
