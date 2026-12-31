using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Composition des questions. Les questions générées alternent « que veut dire… ? » (QCM) et
/// « comment dit-on… ? » (à taper) ; un QCM sans trois mauvaises réponses distinctes devient « comment dit-on… ? ».
/// </summary>
public sealed class QuestionBuilder : IQuestionBuilder
{
    private const int Distractors = 3;

    public IReadOnlyList<TestQuestion> BuildThemeTest(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int maxQuestions,
        int maxFreeExercises,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(exercises);
        ArgumentNullException.ThrowIfNull(random);

        return Compose(Shuffle(items, random).Take(maxQuestions), exercises, distractors, maxFreeExercises, random);
    }

    public IReadOnlyList<TestQuestion> BuildLevelTest(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int maxQuestions,
        int maxFreeExercises,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(exercises);
        ArgumentNullException.ThrowIfNull(random);

        // Un élément de chaque thème d'abord (dans un ordre tiré au hasard), puis les autres au hasard.
        var shuffled = Shuffle(items, random);
        var firsts = shuffled.GroupBy(i => i.ThemeId).Select(g => g.First()).ToList();
        var picked = firsts.Concat(shuffled.Except(firsts)).Take(maxQuestions);
        return Compose(picked, exercises, distractors, maxFreeExercises, random);
    }

    private List<TestQuestion> Compose(
        IEnumerable<QuestionItem> picked,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int maxFreeExercises,
        Random random)
    {
        var used = new HashSet<Guid>();
        var questions = OnePerItem(picked, exercises, distractors, used, random);
        questions.AddRange(Shuffle(exercises.Where(e => e.ItemIds.Count == 0 && !used.Contains(e.Id)), random)
            .Take(maxFreeExercises)
            .Select(e => FromExercise(e, random)));

        return Shuffle(questions, random);
    }

    public IReadOnlyList<TestQuestion> BuildQuiz(
        IReadOnlyList<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        int minQuestions,
        int maxQuestions,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(random);

        var order = Shuffle(items, random);
        var questions = OnePerItem(order.Take(maxQuestions), exercises, distractors, [], random);

        // Peu d'éléments : une seconde question, de l'autre sorte, sur les mêmes éléments.
        foreach (var item in order)
        {
            if (questions.Count >= minQuestions)
            {
                break;
            }

            var asked = questions.Where(q => q.ItemIds.Contains(item.Id)).Select(q => q.Source).ToHashSet();
            var next = asked.Contains(QuestionSource.ItemProduce) ? Meaning(item, distractors, random) : Produce(item);
            if (!asked.Contains(next.Source))
            {
                questions.Add(next);
            }
        }

        return Shuffle(questions, random);
    }

    public TestQuestion FromExercise(QuestionExercise exercise, Random random)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(random);

        var (format, options) = exercise.Type switch
        {
            ExerciseType.MultipleChoice => (QuestionFormat.Choice, Shuffle(exercise.Choices, random)),
            ExerciseType.Reorder => (QuestionFormat.Reorder, Scramble(ExerciseService.Words(exercise.Answers[0]), random)),
            _ => (QuestionFormat.Typed, (IReadOnlyList<string>)[]),
        };

        return new TestQuestion(
            format,
            QuestionSource.Exercise,
            exercise.Prompt,
            exercise.PromptTranslation,
            options,
            exercise.Answers,
            exercise.Explanation,
            exercise.ItemIds,
            exercise.Id,
            exercise.Type,
            exercise.Direction,
            exercise.ImageUrl,
            exercise.ImageCredit);
    }

    /// <summary>Une question par élément : un exercice lié pas encore posé s'il y en a, sinon une question générée.</summary>
    private List<TestQuestion> OnePerItem(
        IEnumerable<QuestionItem> items,
        IReadOnlyList<QuestionExercise> exercises,
        IReadOnlyList<QuestionItem> distractors,
        HashSet<Guid> used,
        Random random)
    {
        var questions = new List<TestQuestion>();
        var generated = 0;
        foreach (var item in items)
        {
            var linked = exercises.Where(e => e.ItemIds.Contains(item.Id) && !used.Contains(e.Id)).ToList();
            if (linked.Count > 0)
            {
                var exercise = linked[random.Next(linked.Count)];
                used.Add(exercise.Id);
                questions.Add(FromExercise(exercise, random));
                continue;
            }

            questions.Add(generated++ % 2 == 0 ? Meaning(item, distractors, random) : Produce(item));
        }

        return questions;
    }

    /// <summary>
    /// « Que veut dire… ? » : trois mauvaises réponses du même thème et niveau, puis du même niveau ailleurs ;
    /// jamais une traduction identique à la bonne.
    /// </summary>
    private static TestQuestion Meaning(QuestionItem item, IReadOnlyList<QuestionItem> pool, Random random)
    {
        var taken = new HashSet<string>(StringComparer.Ordinal) { Key(item.French) };
        var wrong = new List<string>(Distractors);
        var candidates = pool.Where(p => p.Id != item.Id && p.Level == item.Level).ToList();
        var ordered = Shuffle(candidates.Where(p => p.ThemeId == item.ThemeId), random)
            .Concat(Shuffle(candidates.Where(p => p.ThemeId != item.ThemeId), random));
        foreach (var candidate in ordered)
        {
            if (wrong.Count == Distractors)
            {
                break;
            }

            if (taken.Add(Key(candidate.French)))
            {
                wrong.Add(candidate.French);
            }
        }

        if (wrong.Count < Distractors)
        {
            return Produce(item);
        }

        return new TestQuestion(
            QuestionFormat.Choice,
            QuestionSource.ItemMeaning,
            item.English,
            null,
            Shuffle(wrong.Append(item.French), random),
            [item.French],
            null,
            [item.Id]);
    }

    /// <summary>« Comment dit-on… ? » : le français affiché, l'anglais à taper.</summary>
    private static TestQuestion Produce(QuestionItem item)
        => new(QuestionFormat.Typed, QuestionSource.ItemProduce, item.French, null, [], [item.English], null, [item.Id]);

    /// <summary>Mots mélangés, dans un ordre différent de la phrase quand c'est possible.</summary>
    private static List<string> Scramble(IReadOnlyList<string> words, Random random)
    {
        var scrambled = Shuffle(words, random);
        for (var attempt = 0; attempt < 10 && scrambled.SequenceEqual(words); attempt++)
        {
            scrambled = Shuffle(words, random);
        }

        return scrambled;
    }

    private static List<T> Shuffle<T>(IEnumerable<T> source, Random random)
    {
        var list = source.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }

    private static string Key(string text) => text.Trim().ToUpperInvariant();
}
