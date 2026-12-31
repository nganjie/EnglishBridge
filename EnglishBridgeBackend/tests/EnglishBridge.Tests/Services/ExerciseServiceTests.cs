using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ExerciseServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private static SaveExerciseRequest Choice(Guid themeId, string prompt = "My father's sister is my ___.", uint? version = null)
        => new(
            themeId,
            CefrLevel.A1,
            ExerciseType.MultipleChoice,
            null,
            prompt,
            "La sœur de mon père est ma ___.",
            ["aunt", "uncle", "cousin"],
            ["aunt"],
            "Aunt : la sœur d'un parent.",
            [],
            null,
            version);

    private static SaveExerciseRequest Typed(Guid themeId, ExerciseType type, string prompt, params string[] answers)
        => new(themeId, CefrLevel.A1, type, type == ExerciseType.Translation ? TranslationDirection.FrToEn : null, prompt, null, [], answers, null, [], null);

    private static IReadOnlyDictionary<string, string> Fields(EnglishBridge.Models.ApiResponse<ExerciseDto> result)
    {
        result.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        return result.Details.ShouldBeAssignableTo<IReadOnlyDictionary<string, string>>()!;
    }

    [Fact]
    public async Task Create_ByOwnerThenByAi_SetsStatusFromActor()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);

        var mine = await new ExerciseService(context, TestActor.Admin).CreateAsync(Choice(theme.Id), ct);
        var ai = await new ExerciseService(context, TestActor.Ai).CreateAsync(Typed(theme.Id, ExerciseType.Translation, "Ma tante est ici."), ct);

        ai.ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid); // pas de réponse
        ai = await new ExerciseService(context, TestActor.Ai).CreateAsync(Typed(theme.Id, ExerciseType.Translation, "Ma tante est ici.", "My aunt is here."), ct);

        mine.Data!.Status.ShouldBe(ContentStatus.Validated);
        mine.Data.Choices.ShouldBe(["aunt", "uncle", "cousin"]);
        ai.Data!.Status.ShouldBe(ContentStatus.PendingReview);
        ai.Data.Source.ShouldBe(ContentSource.Ai);
        ai.Data.Direction.ShouldBe(TranslationDirection.FrToEn);
    }

    [Fact]
    public async Task Create_MultipleChoice_RequiresThreeToFiveDistinctChoicesContainingTheAnswers()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ExerciseService(context, TestActor.Admin);

        Fields(await service.CreateAsync(Choice(theme.Id) with { Choices = ["aunt", "uncle"] }, ct)).Keys.ShouldBe(["choices"]);
        Fields(await service.CreateAsync(Choice(theme.Id) with { Choices = ["aunt", "Aunt", "uncle"] }, ct)).Keys.ShouldBe(["choices"]);
        Fields(await service.CreateAsync(Choice(theme.Id) with { Answers = ["niece"] }, ct)).Keys.ShouldBe(["answers"]);
        Fields(await service.CreateAsync(Choice(theme.Id) with { Direction = TranslationDirection.EnToFr }, ct)).Keys.ShouldBe(["direction"]);
    }

    [Fact]
    public async Task Create_ChecksEachTypeShape()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ExerciseService(context, TestActor.Admin);

        Fields(await service.CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "She is my aunt.", "aunt"), ct)).Keys.ShouldBe(["prompt"]);
        Fields(await service.CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "___ is my ___.", "She"), ct)).Keys.ShouldBe(["prompt"]);
        Fields(await service.CreateAsync(Typed(theme.Id, ExerciseType.Translation, "Ma tante.", "My aunt.") with { Direction = null }, ct)).Keys.ShouldBe(["direction"]);
        Fields(await service.CreateAsync(Typed(theme.Id, ExerciseType.Reorder, "Remets dans l'ordre.", "aunt"), ct)).Keys.ShouldBe(["answers"]);
        Fields(await service.CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "She is my ___.", "aunt") with { Choices = ["aunt"] }, ct)).Keys.ShouldBe(["choices"]);

        (await service.CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "She is my ___.", "aunt"), ct)).Success.ShouldBeTrue();
        (await service.CreateAsync(Typed(theme.Id, ExerciseType.Reorder, "Ma tante est ici.", "My aunt is here."), ct)).Success.ShouldBeTrue();
    }

    [Fact]
    public async Task Create_LinkedItemsAndLessonMustBelongToTheTheme()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        var other = await ContentSamples.CreateThemeAsync(database, ct);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "aunt", ct);
        var foreign = await ContentSamples.AddItemAsync(database, other.Id, "uncle", ct);
        var lesson = await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A1, ct);
        var lessonA2 = await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A2, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ExerciseService(context, TestActor.Admin);

        Fields(await service.CreateAsync(Choice(theme.Id) with { ItemIds = [item.Id, foreign.Id] }, ct)).Keys.ShouldBe(["item_ids"]);
        Fields(await service.CreateAsync(Choice(theme.Id) with { LessonId = lessonA2.Id }, ct)).Keys.ShouldBe(["lesson_id"]);
        (await service.CreateAsync(Choice(Guid.NewGuid()), ct)).ErrorCode.ShouldBe(ContentErrorCodes.ParentNotFound);

        var created = await service.CreateAsync(Choice(theme.Id) with { ItemIds = [item.Id, item.Id], LessonId = lesson.Id }, ct);

        created.Data!.ItemIds.ShouldBe([item.Id]);
        created.Data.LessonId.ShouldBe(lesson.Id);
    }

    [Fact]
    public async Task Create_SamePromptTypeAndLevel_IsTaken()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var service = new ExerciseService(context, TestActor.Admin);
        await service.CreateAsync(Choice(theme.Id), ct);

        (await service.CreateAsync(Choice(theme.Id, "MY FATHER'S SISTER IS MY ___."), ct)).ErrorCode.ShouldBe(ContentErrorCodes.NameTaken);
        (await service.CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "My father's sister is my ___.", "aunt"), ct)).Success.ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateByAi_GoesBackToReview_AndDeleteIsJournaled()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        var exercise = (await new ExerciseService(context, TestActor.Admin).CreateAsync(Choice(theme.Id), ct)).Data!;
        var ai = new ExerciseService(context, TestActor.Ai);

        (await ai.UpdateAsync(exercise.Id, Choice(theme.Id), ct)).ErrorCode.ShouldBe(ContentErrorCodes.ValidationInvalid);
        var updated = await ai.UpdateAsync(exercise.Id, Choice(theme.Id) with { Explanation = "Aunt = tante.", Version = exercise.Version }, ct);
        (await ai.UpdateAsync(exercise.Id, Choice(theme.Id) with { Version = exercise.Version }, ct)).ErrorCode.ShouldBe(ContentErrorCodes.ConcurrentUpdate);
        (await ai.DeleteAsync(exercise.Id, ct)).Success.ShouldBeTrue();

        updated.Data!.Status.ShouldBe(ContentStatus.PendingReview);
        updated.Data.Explanation.ShouldBe("Aunt = tante.");
        (await ai.GetAsync(exercise.Id, ct)).ErrorCode.ShouldBe(ContentErrorCodes.NotFound);
        var journal = await context.AuditLog.Where(e => e.EntityId == exercise.Id).Select(e => e.Action).ToListAsync(ct);
        journal.ShouldBe([AuditAction.Created, AuditAction.Updated, AuditAction.Deleted], ignoreOrder: true);
    }

    [Fact]
    public async Task List_FiltersByThemeTypeAndStatus()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        await new ExerciseService(context, TestActor.Admin).CreateAsync(Choice(theme.Id), ct);
        await new ExerciseService(context, TestActor.Ai).CreateAsync(Typed(theme.Id, ExerciseType.FillBlank, "She is my ___.", "aunt"), ct);
        var service = new ExerciseService(context, TestActor.Admin);

        (await service.ListAsync(new ExerciseQuery(theme.Id), ct)).Data!.Count.ShouldBe(2);
        (await service.ListAsync(new ExerciseQuery(theme.Id, Type: ExerciseType.FillBlank), ct)).Data!.ShouldHaveSingleItem();
        (await service.ListAsync(new ExerciseQuery(theme.Id, Status: ContentStatus.Validated), ct)).Data!.ShouldHaveSingleItem().Type.ShouldBe(ExerciseType.MultipleChoice);
    }

    [Fact]
    public async Task Image_IsKept_AndReachesTheTestQuestion()
    {
        var theme = await ContentSamples.CreateThemeAsync(database, ct);
        await using var context = database.CreateContext(TestActor.Admin);
        const string url = "/api/media/0123456789abcdef0123456789abcdef.jpg";

        var exercise = (await new ExerciseService(context, TestActor.Admin).CreateAsync(Choice(theme.Id) with { ImageUrl = url }, ct)).Data!;
        var question = new QuestionBuilder().FromExercise(
            new QuestionExercise(exercise.Id, exercise.Type, exercise.Direction, exercise.Prompt, exercise.PromptTranslation,
                exercise.Choices, exercise.Answers, exercise.Explanation, exercise.ItemIds, exercise.ImageUrl, exercise.ImageCredit),
            new Random(1));

        (exercise.ImageUrl, exercise.ImageCredit).ShouldBe((url, null));
        question.ImageUrl.ShouldBe(url);
    }
}
