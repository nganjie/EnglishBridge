using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Tests.Services;

public sealed class QuestionBuilderTests
{
    private static readonly Guid Theme = Guid.NewGuid();
    private static readonly Guid OtherTheme = Guid.NewGuid();
    private readonly QuestionBuilder builder = new();

    private static QuestionItem Item(string english, string french, Guid? theme = null, CefrLevel level = CefrLevel.A1)
        => new(Guid.NewGuid(), theme ?? Theme, level, english, french);

    private static QuestionExercise Exercise(ExerciseType type, string prompt, IReadOnlyList<string> answers, IReadOnlyList<Guid>? items = null, IReadOnlyList<string>? choices = null)
        => new(Guid.NewGuid(), type, type == ExerciseType.Translation ? TranslationDirection.FrToEn : null, prompt, "Aide.", choices ?? [], answers, "Explication.", items ?? []);

    private static List<QuestionItem> Family()
        =>
        [
            Item("mother", "mère"), Item("father", "père"), Item("sister", "sœur"), Item("brother", "frère"),
            Item("aunt", "tante"), Item("uncle", "oncle"), Item("cousin", "cousin"), Item("niece", "nièce"),
        ];

    [Fact]
    public void ThemeTest_OneQuestionPerItem_HalfMultipleChoice()
    {
        var items = Family();

        var questions = builder.BuildThemeTest(items, [], items, 20, 5, new Random(1));

        questions.Count.ShouldBe(8);
        questions.SelectMany(q => q.ItemIds).ShouldBe(items.Select(i => i.Id), ignoreOrder: true);
        questions.Count(q => q.Format == QuestionFormat.Choice).ShouldBe(4);
        questions.Count(q => q.Source == QuestionSource.ItemProduce).ShouldBe(4);
    }

    [Fact]
    public void ThemeTest_CapsQuestions_AndAddsFreeExercises()
    {
        var items = Enumerable.Range(0, 30).Select(i => Item($"word{i}", $"mot{i}")).ToList();
        var free = Enumerable.Range(0, 8).Select(i => Exercise(ExerciseType.FillBlank, $"Sentence {i} ___.", ["is"])).ToList();

        var questions = builder.BuildThemeTest(items, free, items, 20, 5, new Random(2));

        questions.Count.ShouldBe(25);
        questions.Count(q => q.Source == QuestionSource.Exercise).ShouldBe(5);
        questions.SelectMany(q => q.ItemIds).Distinct().Count().ShouldBe(20);
    }

    [Fact]
    public void ThemeTest_PrefersLinkedExercise()
    {
        var items = Family();
        var linked = Exercise(ExerciseType.FillBlank, "My father's sister is my ___.", ["aunt"], [items[4].Id]);

        var questions = builder.BuildThemeTest(items, [linked], items, 20, 5, new Random(3));

        questions.Count.ShouldBe(8);
        var question = questions.Single(q => q.ItemIds.Contains(items[4].Id));
        (question.Source, question.ExerciseId, question.Format).ShouldBe((QuestionSource.Exercise, linked.Id, QuestionFormat.Typed));
        question.Hint.ShouldBe("Aide.");
        question.Explanation.ShouldBe("Explication.");
    }

    [Fact]
    public void Meaning_TakesDistractorsFromThemeThenLevel_NeverTheSameTranslation()
    {
        var mother = Item("mother", "mère");
        var pool = new List<QuestionItem>
        {
            mother, Item("mum", "mère"), Item("father", "père"),
            Item("cat", "chat", OtherTheme), Item("dog", "chien", OtherTheme), Item("hard", "difficile", OtherTheme, CefrLevel.B2),
        };

        var questions = builder.BuildThemeTest([mother], [], pool, 20, 5, new Random(4));

        var question = questions.ShouldHaveSingleItem();
        question.Format.ShouldBe(QuestionFormat.Choice);
        question.Prompt.ShouldBe("mother");
        question.Answers.ShouldBe(["mère"]);
        question.Options.ShouldBe(["mère", "père", "chat", "chien"], ignoreOrder: true);
    }

    [Fact]
    public void Meaning_WithoutEnoughDistractors_BecomesTyped()
    {
        var items = new List<QuestionItem> { Item("mother", "mère"), Item("father", "père") };

        var questions = builder.BuildThemeTest(items, [], items, 20, 5, new Random(5));

        questions.ShouldAllBe(q => q.Format == QuestionFormat.Typed && q.Source == QuestionSource.ItemProduce);
        questions.Select(q => q.Prompt).ShouldBe(["mère", "père"], ignoreOrder: true);
        questions.Select(q => q.Answers[0]).ShouldBe(["mother", "father"], ignoreOrder: true);
    }

    [Fact]
    public void FromExercise_ShufflesChoicesAndWords()
    {
        var choice = Exercise(ExerciseType.MultipleChoice, "Pick.", ["aunt"], choices: ["aunt", "uncle", "cousin", "niece"]);
        var reorder = Exercise(ExerciseType.Reorder, "Ma tante habite à Londres.", ["My aunt lives in London."]);

        var c = builder.FromExercise(choice, new Random(6));
        var r = builder.FromExercise(reorder, new Random(6));

        c.Format.ShouldBe(QuestionFormat.Choice);
        c.Options.ShouldBe(["aunt", "uncle", "cousin", "niece"], ignoreOrder: true);
        r.Format.ShouldBe(QuestionFormat.Reorder);
        r.Options.ShouldBe(["My", "aunt", "lives", "in", "London."], ignoreOrder: true);
        string.Join(' ', r.Options).ShouldNotBe("My aunt lives in London.");
        (r.ExerciseType, r.Prompt).ShouldBe((ExerciseType.Reorder, "Ma tante habite à Londres."));
    }

    [Fact]
    public void SameSeed_SameQuestions()
    {
        var items = Family();

        var a = builder.BuildThemeTest(items, [], items, 20, 5, new Random(7));
        var b = builder.BuildThemeTest(items, [], items, 20, 5, new Random(7));

        a.Select(q => $"{q.Prompt}|{string.Join(',', q.Options)}").ShouldBe(b.Select(q => $"{q.Prompt}|{string.Join(',', q.Options)}"));
    }

    [Fact]
    public void Quiz_BetweenMinAndMaxQuestions()
    {
        var three = Family().Take(3).ToList();
        var many = Family();

        var small = builder.BuildQuiz(three, [], many, 5, 8, new Random(8));
        var large = builder.BuildQuiz(many, [], many, 5, 8, new Random(8));

        small.Count.ShouldBe(5);
        small.SelectMany(q => q.ItemIds).Distinct().Count().ShouldBe(3);
        large.Count.ShouldBe(8);
    }
}
