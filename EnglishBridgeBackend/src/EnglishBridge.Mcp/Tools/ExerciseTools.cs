using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Exercices : ajout par lot, correction, suppression, liste.</summary>
[McpServerToolType]
public sealed class ExerciseTools(IEnglishBridgeApiClient api)
{
    public const int MaxBatchSize = 50;

    private const string ExerciseShape = """
        Exercise types: multiple_choice (3 to 5 distinct choices; answers = the correct choice(s), taken from the
        choices), fill_blank (the prompt contains "___" exactly once; answers = the accepted words for the blank),
        translation (direction fr_to_en or en_to_fr; the prompt is the sentence to translate; answers = accepted
        translations, the most natural first), reorder (answers[0] is the correct sentence, at least two words; the
        platform shuffles its words; the prompt is its French meaning). Give every accepted variant in answers.
        prompt_translation is an optional French help shown under the prompt; explanation is a short French
        explanation shown after the answer. item_ids links the items the exercise practises (from
        get_theme_content); lesson_id makes it the check exercise of a lesson of the same theme and level.
        Optional image: image_url is a direct upload.wikimedia.org link (https, .jpg/.jpeg/.png/.webp/.gif/.svg) that you
        have checked exists and illustrates the situation (a scene, an object); image_credit (author and licence as
        Wikimedia Commons gives them) is then required. Leave images out when they add nothing.
        Learners also get questions generated from items, so write exercises that practise usage: grammar in
        context, collocations, word order, false friends.
        """;

    [McpServerTool(Name = "add_exercises", Title = "Add exercises")]
    [Description($"Add up to 50 exercises to a theme, all at the same CEFR level. {ExerciseShape} The result reports each exercise: created, duplicate (same prompt and type at this level) or invalid (with the fields in error). Everything added waits for the owner's review.")]
    public async Task<AddExercisesReport> AddExercisesAsync(
        [Description("Theme id, from get_catalog.")] Guid theme_id,
        [Description("CEFR level of every exercise of the batch.")] CefrLevel level,
        [Description("Exercises to add, 50 max.")] IReadOnlyList<NewExerciseRequest> exercises,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(exercises);
        if (exercises.Count is 0 or > MaxBatchSize)
        {
            throw new ApiCallException(ContentErrorCodes.ValidationInvalid, $"Send between 1 and {MaxBatchSize} exercises.");
        }

        var results = new List<AddExerciseResult>(exercises.Count);
        for (var index = 0; index < exercises.Count; index++)
        {
            var e = exercises[index];
            try
            {
                await api.PostAsync(
                    "ai/exercises",
                    new SaveExerciseRequest(theme_id, level, e.Type, e.Direction, e.Prompt, e.PromptTranslation, e.Choices, e.Answers, e.Explanation, e.ItemIds, e.LessonId, null, e.ImageUrl, e.ImageCredit),
                    cancellationToken);
                results.Add(new AddExerciseResult(index, e.Prompt, "created", null));
            }
            catch (ApiCallException ex) when (ex.ErrorCode != ApiCallException.UnavailableCode)
            {
                var outcome = ex.ErrorCode == ContentErrorCodes.NameTaken ? "duplicate" : "invalid";
                results.Add(new AddExerciseResult(index, e.Prompt, outcome, ex.Message));
            }
        }

        return new AddExercisesReport(
            results.Count(r => r.Outcome == "created"),
            results.Count(r => r.Outcome == "duplicate"),
            results.Count(r => r.Outcome == "invalid"),
            results);
    }

    [McpServerTool(Name = "list_exercises", Title = "List exercises", ReadOnly = true)]
    [Description("List the exercises of a theme (all statuses), optionally at one CEFR level and of one type.")]
    public Task<JsonElement> ListExercisesAsync(
        [Description("Theme id.")] Guid theme_id,
        [Description("CEFR level, or null for all.")] CefrLevel? level = null,
        [Description("Exercise type, or null for all.")] ExerciseType? type = null,
        CancellationToken cancellationToken = default)
    {
        var query = $"ai/exercises?theme_id={theme_id}";
        if (level is { } l)
        {
            query += $"&level={JsonNamingPolicy.SnakeCaseLower.ConvertName(l.ToString())}";
        }

        if (type is { } t)
        {
            query += $"&type={JsonNamingPolicy.SnakeCaseLower.ConvertName(t.ToString())}";
        }

        return api.GetAsync(query, cancellationToken);
    }

    [McpServerTool(Name = "update_exercise", Title = "Update exercise", Idempotent = true)]
    [Description($"Correct an exercise. All fields are replaced, so send the full exercise. Requires the current version. A corrected exercise goes back to the owner's review queue. {ExerciseShape}")]
    public Task<JsonElement> UpdateExerciseAsync(
        [Description("Exercise id.")] Guid exercise_id,
        [Description("Theme id: the current one, or another one to move the exercise.")] Guid theme_id,
        [Description("CEFR level.")] CefrLevel level,
        [Description("Exercise type.")] ExerciseType type,
        [Description("Prompt.")] string prompt,
        [Description("Accepted answers, the one to display first.")] IReadOnlyList<string> answers,
        [Description("Current version of the exercise.")] uint version,
        [Description("Translation direction (translation only).")] TranslationDirection? direction = null,
        [Description("French help under the prompt, or null.")] string? prompt_translation = null,
        [Description("Choices (multiple_choice only).")] IReadOnlyList<string>? choices = null,
        [Description("Short French explanation, or null.")] string? explanation = null,
        [Description("Linked item ids.")] IReadOnlyList<Guid>? item_ids = null,
        [Description("Lesson id, or null.")] Guid? lesson_id = null,
        [Description("Direct upload.wikimedia.org link to an illustration; null removes it.")] string? image_url = null,
        [Description("Author and licence of the image (required with an image).")] string? image_credit = null,
        CancellationToken cancellationToken = default)
        => api.PutAsync(
            $"ai/exercises/{exercise_id}",
            new SaveExerciseRequest(theme_id, level, type, direction, prompt, prompt_translation, choices, answers, explanation, item_ids, lesson_id, version, image_url, image_credit),
            cancellationToken);

    [McpServerTool(Name = "delete_exercise", Title = "Delete exercise", Destructive = true)]
    [Description("Delete an exercise. The deletion is recorded in the journal with the exercise's previous state.")]
    public async Task<string> DeleteExerciseAsync([Description("Exercise id.")] Guid exercise_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/exercises/{exercise_id}", cancellationToken);
        return $"Exercise {exercise_id} deleted.";
    }
}
