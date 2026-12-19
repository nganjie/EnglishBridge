using System.Text.Json;
using Anthropic.Helpers;
using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Tests.Services;

public sealed class ClaudeWritingCorrectorTests
{
    [Fact]
    public void Schema_UsesTheNamesGivenInThePrompt()
    {
        var schema = JsonSerializer.Serialize(StructuredOutput.CreateBetaJsonFormat<ClaudeCorrection>());

        foreach (var name in new[] { "corrected", "natural", "mistakes", "feedback", "estimated_level", "original", "correction", "category", "explanation" })
        {
            schema.ShouldContain($"\"{name}\"");
        }
    }

    [Fact]
    public void ToCorrection_MapsCategoriesAndLevel_AndDropsEmptyMistakes()
    {
        var parsed = new ClaudeCorrection
        {
            Corrected = " I went to school. ",
            Natural = "",
            Feedback = "Bravo.",
            EstimatedLevel = "a2",
            Mistakes =
            [
                new ClaudeMistake { Original = "goed", Correction = "went", Category = "grammar", Explanation = "Verbe irrégulier." },
                new ClaudeMistake { Original = "scool", Correction = "school", Category = "SPELLING", Explanation = "Orthographe." },
                new ClaudeMistake { Original = "x", Correction = "y", Category = "unknown", Explanation = "?" },
                new ClaudeMistake { Original = " ", Correction = null },
            ],
        };

        var correction = ClaudeWritingCorrector.ToCorrection(parsed)!;

        correction.Corrected.ShouldBe("I went to school.");
        correction.Natural.ShouldBe("I went to school.");
        correction.EstimatedLevel.ShouldBe(CefrLevel.A2);
        correction.Mistakes.Select(m => m.Category).ShouldBe([MistakeCategory.Grammar, MistakeCategory.Spelling, MistakeCategory.Grammar]);
        ClaudeWritingCorrector.ToCorrection(new ClaudeCorrection()).ShouldBeNull();
        ClaudeWritingCorrector.ToCorrection(null).ShouldBeNull();
    }
}
