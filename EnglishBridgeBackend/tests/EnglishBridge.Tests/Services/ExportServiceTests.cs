using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.Extensions.Time.Testing;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ExportServiceTests(TestDatabaseFixture database)
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExportContent_GivesValidatedContentInTheImportFormat_ThatImportsBackAsIs()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var aunt = await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("aunt"), Ct);
        await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("pending"), Ct, ContentStatus.PendingReview);
        var lesson = await AddLessonAsync(theme.Id);
        await ContentSamples.AddExerciseAsync(database, theme.Id, Ct, itemIds: [aunt.Id], lessonId: lesson.Id, answers: [aunt.English]);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            context.ImmersionResources.Add(new ImmersionResource
            {
                ThemeId = theme.Id, Level = CefrLevel.A2, Kind = ResourceKind.Reading, Title = "At the market", Summary = "Au marché.",
                Text = "I buy bread.", Status = ContentStatus.Validated, Source = ContentSource.Manual,
            });
            await context.SaveChangesAsync(Ct);
        }

        var document = (await Service(TestActor.Admin).ExportContentAsync(Ct)).Data!;

        var domain = document.Domains!.Single(d => d.Name == theme.Domain!.Name);
        var exported = domain.Themes!.ShouldHaveSingleItem();
        exported.Name.ShouldBe(theme.Name);
        exported.Items!.ShouldHaveSingleItem().English.ShouldBe(aunt.English);
        exported.Lessons!.ShouldHaveSingleItem().Title.ShouldBe(lesson.Title);
        var exercise = exported.Exercises!.ShouldHaveSingleItem();
        exercise.Items.ShouldBe([aunt.English]);
        exercise.Lesson.ShouldBe(lesson.Title);
        exported.Resources!.ShouldHaveSingleItem().Text.ShouldBe("I buy bread.");

        var copy = new ImportDocument([domain with { Name = ContentSamples.UniqueName("Copie") }]);
        await using var importContext = database.CreateContext(TestActor.Admin);
        var report = await new ContentImportService(importContext, TestActor.Admin).ImportAsync(copy, dryRun: false, Ct);
        report.Success.ShouldBeTrue();
        report.Data!.Created.ShouldBe(new ImportCounts(1, 1, 1, 1, 1, 1));

        await using var againContext = database.CreateContext(TestActor.Admin);
        var again = await new ContentImportService(againContext, TestActor.Admin).ImportAsync(copy, dryRun: false, Ct);
        again.Data!.Created.ShouldBe(new ImportCounts(0, 0, 0, 0, 0, 0));
        again.Data.Skipped.Select(s => s.Path).ShouldContain("domains[0].themes[0].resources[0]");
    }

    [Fact]
    public async Task ExportLearner_GivesOnlyTheLearnersOwnData_WithTextInsteadOfIds()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, ContentSamples.UniqueName("cheap"), Ct);
        var learner = await LearnerAsync();
        var other = await LearnerAsync();
        await using (var context = database.CreateContext())
        {
            context.ReviewCards.AddRange(
                new ReviewCard { UserId = learner.Id, ItemId = item.Id, Skill = Skill.Recognize, Due = clock.GetUtcNow(), CreatedAt = clock.GetUtcNow(), Reps = 3 },
                new ReviewCard { UserId = other.Id, ItemId = item.Id, Skill = Skill.Recognize, Due = clock.GetUtcNow(), CreatedAt = clock.GetUtcNow() });
            context.SavedWords.Add(new SavedWord
            {
                UserId = learner.Id, Word = "cheap", NormalizedWord = "cheap", Sentence = "A cheap flight.", ItemId = item.Id, CreatedAt = clock.GetUtcNow(),
            });
            await context.SaveChangesAsync(Ct);
        }

        var export = (await Service(new TestActor(ActorType.User, learner.Id)).ExportLearnerAsync(Ct)).Data!;

        export.ExportedAt.ShouldBe(clock.GetUtcNow());
        export.Profile.Email.ShouldBe(learner.Email);
        var card = export.Cards.ShouldHaveSingleItem();
        card.English.ShouldBe(item.English);
        card.Theme.ShouldBe(theme.Name);
        card.Reps.ShouldBe(3);
        export.SavedWords.ShouldHaveSingleItem().Item.ShouldBe(item.English);
        export.Tests.ShouldBeEmpty();
        export.Mistakes.ShouldBeEmpty();
    }

    private async Task<Lesson> AddLessonAsync(Guid themeId)
    {
        await using var context = database.CreateContext(TestActor.Admin);
        var lesson = new Lesson
        {
            ThemeId = themeId, Level = CefrLevel.A1, Title = ContentSamples.UniqueName("Possessives"),
            SummaryEn = "Summary.", SummaryFr = "Résumé.", ExplanationEn = "Explanation.", ExplanationFr = "Explication.",
            Examples = [new BilingualText("My aunt.", "Ma tante.")], Status = ContentStatus.Validated, Source = ContentSource.Manual,
        };
        context.Lessons.Add(lesson);
        await context.SaveChangesAsync(Ct);
        return lesson;
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private ExportService Service(TestActor actor) => new(database.CreateContext(actor), actor, clock);
}
