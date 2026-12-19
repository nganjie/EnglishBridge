using EnglishBridge.Api.Services;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ReviewServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private async Task<Lesson> AddLessonAsync(Guid themeId, ContentStatus status)
    {
        await using var context = database.CreateContext(TestActor.Ai);
        var lesson = new Lesson
        {
            ThemeId = themeId,
            Level = CefrLevel.A2,
            Title = "Past simple",
            SummaryEn = "s",
            SummaryFr = "s",
            ExplanationEn = "e",
            ExplanationFr = "e",
            Status = status,
            Source = ContentSource.Ai,
        };
        context.Lessons.Add(lesson);
        await context.SaveChangesAsync(ct);
        return lesson;
    }

    [Fact]
    public async Task List_PendingByDefault_ItemsAndLessons_FilteredByTheme()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "pending", ct, ContentStatus.PendingReview);
        await ContentSamples.AddItemAsync(database, theme.Id, "validated", ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "rejected", ct, ContentStatus.Rejected);
        await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ReviewService(context);

        var pending = await service.ListAsync(new ReviewQuery(ThemeId: theme.Id), ct);
        var rejected = await service.ListAsync(new ReviewQuery(Status: ContentStatus.Rejected, ThemeId: theme.Id), ct);
        var lessonsOnly = await service.ListAsync(new ReviewQuery(Kind: ReviewKind.Lesson, ThemeId: theme.Id), ct);

        pending.Data!.Meta.Total.ShouldBe(2);
        pending.Data.Data.Select(e => e.Text).ShouldBe(["pending", "Past simple"], ignoreOrder: true);
        pending.Data.Data.ShouldAllBe(e => e.ThemeName == theme.Name);
        rejected.Data!.Data.Single().Text.ShouldBe("rejected");
        lessonsOnly.Data!.Data.Single().Kind.ShouldBe(ReviewKind.Lesson);
    }

    [Fact]
    public async Task List_GivesItemAudio_ForListeningBeforeValidation()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using (var write = database.CreateContext(TestActor.Ai))
        {
            var item = ContentSamples.NewItem(theme.Id, "live", status: ContentStatus.PendingReview);
            item.HumanAudioUrl = "https://upload.wikimedia.org/wikipedia/commons/0/0a/En-us-live.ogg";
            item.PronunciationCheckNeeded = true;
            write.Items.Add(item);
            await write.SaveChangesAsync(ct);
        }

        await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);

        var entries = (await new ReviewService(context).ListAsync(new ReviewQuery(ThemeId: theme.Id), ct)).Data!.Data;

        var entry = entries.Single(e => e.Kind == ReviewKind.Item);
        entry.HumanAudioUrl.ShouldEndWith("En-us-live.ogg");
        entry.PronunciationCheckNeeded.ShouldBeTrue();
        var lesson = entries.Single(e => e.Kind == ReviewKind.Lesson);
        (lesson.HumanAudioUrl, lesson.PronunciationCheckNeeded).ShouldBe((null, false));
    }

    [Fact]
    public async Task Count_CountsPendingItemsAndLessons()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var before = (await new ReviewService(context).CountAsync(ct)).Data!;
        await ContentSamples.AddItemAsync(database, theme.Id, "one", ct, ContentStatus.PendingReview);
        await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        await ContentSamples.AddExerciseAsync(database, theme.Id, ct, ContentStatus.PendingReview);

        var after = (await new ReviewService(context).CountAsync(ct)).Data!;

        after.ShouldBe(new ReviewCountDto(before.Items + 1, before.Lessons + 1, before.Exercises + 1));
    }

    [Fact]
    public async Task Exercises_AreListedFilteredAndValidated()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await ContentSamples.AddItemAsync(database, theme.Id, "aunt", ct, ContentStatus.PendingReview);
        var exercise = await ContentSamples.AddExerciseAsync(database, theme.Id, ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ReviewService(context);

        var all = (await service.ListAsync(new ReviewQuery(ThemeId: theme.Id), ct)).Data!;
        var only = (await service.ListAsync(new ReviewQuery(Kind: ReviewKind.Exercise, ThemeId: theme.Id), ct)).Data!;
        var byItemType = (await service.ListAsync(new ReviewQuery(Kind: ReviewKind.Exercise, ThemeId: theme.Id, Type: ItemType.Word), ct)).Data!;
        var report = (await service.ValidateAsync(new ReviewSelection(null, null, [new ReviewTarget(exercise.Id, exercise.Version)]), ct)).Data!;

        all.Meta.Total.ShouldBe(2);
        only.Data.ShouldHaveSingleItem().Text.ShouldBe(exercise.Prompt);
        byItemType.Meta.Total.ShouldBe(0);
        report.Results.ShouldHaveSingleItem().Kind.ShouldBe(ReviewKind.Exercise);
        report.Succeeded.ShouldBe(1);
    }

    [Fact]
    public async Task Validate_ProcessesEachLine_RefusingStaleAndAlreadyValidated()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var ok = await ContentSamples.AddItemAsync(database, theme.Id, "ok", ct, ContentStatus.PendingReview);
        var stale = await ContentSamples.AddItemAsync(database, theme.Id, "stale", ct, ContentStatus.PendingReview);
        var done = await ContentSamples.AddItemAsync(database, theme.Id, "done", ct);
        var lesson = await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ReviewService(context).ValidateAsync(new ReviewSelection(
            [new ReviewTarget(ok.Id, ok.Version), new ReviewTarget(stale.Id, stale.Version + 1), new ReviewTarget(done.Id, done.Version)],
            [new ReviewTarget(lesson.Id, lesson.Version)]), ct);

        var report = result.Data!;
        (report.Succeeded, report.Failed).ShouldBe((2, 2));
        report.Results.Single(r => r.Id == stale.Id).ErrorCode.ShouldBe(ContentErrorCodes.ConcurrentUpdate);
        report.Results.Single(r => r.Id == done.Id).ErrorCode.ShouldBe(ContentErrorCodes.InvalidStatus);

        await using var check = database.CreateContext(TestActor.Admin);
        (await check.Items.SingleAsync(i => i.Id == ok.Id, ct)).Status.ShouldBe(ContentStatus.Validated);
        (await check.Items.SingleAsync(i => i.Id == stale.Id, ct)).Status.ShouldBe(ContentStatus.PendingReview);
        (await check.Lessons.SingleAsync(l => l.Id == lesson.Id, ct)).Status.ShouldBe(ContentStatus.Validated);
    }

    [Fact]
    public async Task Reject_SetsRejected_AndJournalsStatusChange()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "bad", ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ReviewService(context).RejectAsync(new ReviewSelection([new ReviewTarget(item.Id, item.Version)], null), ct);

        result.Data!.Succeeded.ShouldBe(1);
        await using var check = database.CreateContext(TestActor.Admin);
        (await check.Items.SingleAsync(i => i.Id == item.Id, ct)).Status.ShouldBe(ContentStatus.Rejected);
        var entry = await check.AuditLog.Where(e => e.EntityId == item.Id && e.Action == AuditAction.Updated).SingleAsync(ct);
        entry.Before!.ShouldContain("pending_review");
        entry.After!.ShouldContain("rejected");
    }

    [Fact]
    public async Task Validate_UnknownOrEmpty_IsReported()
    {
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ReviewService(context);

        var unknown = await service.ValidateAsync(new ReviewSelection([new ReviewTarget(Guid.NewGuid(), 1)], null), ct);
        var empty = await service.ValidateAsync(new ReviewSelection(null, null), ct);

        unknown.Data!.Results.Single().ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        empty.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
    }

    [Fact]
    public async Task Reject_StoresTheReason_AndValidateClearsIt()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "reason", ct, ContentStatus.PendingReview);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            (await new ReviewService(context).RejectAsync(new ReviewSelection([new ReviewTarget(item.Id, item.Version)], null, Reason: "Niveau trop élevé."), ct)).Success.ShouldBeTrue();
        }

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var rejected = await context.Items.SingleAsync(i => i.Id == item.Id, ct);
            rejected.RejectionReason.ShouldBe("Niveau trop élevé.");
            (await new ReviewService(context).ValidateAsync(new ReviewSelection([new ReviewTarget(rejected.Id, rejected.Version)], null, Reason: "ignoré"), ct)).Success.ShouldBeTrue();
        }

        await using var check = database.CreateContext(TestActor.Admin);
        var validated = await check.Items.SingleAsync(i => i.Id == item.Id, ct);
        (validated.Status, validated.RejectionReason).ShouldBe((ContentStatus.Validated, null));
    }

    [Fact]
    public async Task Reject_RefusesATooLongReason()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "long", ct, ContentStatus.PendingReview);
        await using var context = database.CreateContext(TestActor.Admin);

        var result = await new ReviewService(context).RejectAsync(new ReviewSelection([new ReviewTarget(item.Id, item.Version)], null, Reason: new string('x', 501)), ct);

        result.Success.ShouldBeFalse();
        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
    }

    [Fact]
    public async Task ValidateAll_ValidatesEveryPendingContentOfTheFilter_AndJournalsIt()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var other = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "all-1", ct, ContentStatus.PendingReview);
        await ContentSamples.AddItemAsync(database, theme.Id, "all-2", ct, ContentStatus.PendingReview);
        var rejected = await ContentSamples.AddItemAsync(database, theme.Id, "all-rejected", ct, ContentStatus.Rejected);
        var lesson = await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        var exercise = await ContentSamples.AddExerciseAsync(database, theme.Id, ct, ContentStatus.PendingReview);
        var elsewhere = await ContentSamples.AddItemAsync(database, other.Id, "all-other", ct, ContentStatus.PendingReview);

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var report = (await new ReviewService(context).ValidateAllAsync(new ReviewQuery(ThemeId: theme.Id), ct)).Data!;
            (report.Items, report.Lessons, report.Exercises, report.Resources, report.Total).ShouldBe((2, 1, 1, 0, 4));
        }

        await using var check = database.CreateContext(TestActor.Admin);
        (await check.Items.SingleAsync(i => i.Id == item.Id, ct)).Status.ShouldBe(ContentStatus.Validated);
        (await check.Lessons.SingleAsync(l => l.Id == lesson.Id, ct)).Status.ShouldBe(ContentStatus.Validated);
        (await check.Exercises.SingleAsync(e => e.Id == exercise.Id, ct)).Status.ShouldBe(ContentStatus.Validated);
        (await check.Items.SingleAsync(i => i.Id == rejected.Id, ct)).Status.ShouldBe(ContentStatus.Rejected);
        (await check.Items.SingleAsync(i => i.Id == elsewhere.Id, ct)).Status.ShouldBe(ContentStatus.PendingReview);
        (await check.AuditLog.CountAsync(a => a.EntityId == item.Id && a.Action == AuditAction.Updated, ct)).ShouldBe(1);
    }

    [Fact]
    public async Task ValidateAll_WithItemType_KeepsLessonsAndOtherTypesPending()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var word = await ContentSamples.AddItemAsync(database, theme.Id, "type-word", ct, ContentStatus.PendingReview);
        var lesson = await AddLessonAsync(theme.Id, ContentStatus.PendingReview);
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var report = (await new ReviewService(context).ValidateAllAsync(new ReviewQuery(ThemeId: theme.Id, Type: ItemType.Expression), ct)).Data!;
            report.Total.ShouldBe(0);
            report = (await new ReviewService(context).ValidateAllAsync(new ReviewQuery(ThemeId: theme.Id, Type: word.Type), ct)).Data!;
            report.Items.ShouldBe(1);
        }

        await using var check = database.CreateContext(TestActor.Admin);
        (await check.Lessons.SingleAsync(l => l.Id == lesson.Id, ct)).Status.ShouldBe(ContentStatus.PendingReview);
    }
}
