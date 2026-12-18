using EnglishBridge.Api.Services;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Tests.Services;

public sealed class QuestionGraderTests
{
    private readonly QuestionGrader grader = new(new AnswerChecker());

    private static TestQuestion Question(QuestionFormat format, params string[] answers)
        => new(format, QuestionSource.Exercise, "Prompt", null, [], answers, null, []);

    [Theory]
    [InlineData(QuestionFormat.Choice, "aunt", true)]
    [InlineData(QuestionFormat.Choice, " Aunt ", true)]
    [InlineData(QuestionFormat.Choice, "uncle", false)]
    [InlineData(QuestionFormat.Typed, "I'm here", true)]
    [InlineData(QuestionFormat.Typed, "I am here.", true)]
    [InlineData(QuestionFormat.Typed, "he is here", false)]
    [InlineData(QuestionFormat.Reorder, "My aunt lives in London", true)]
    [InlineData(QuestionFormat.Reorder, "My aunt in lives London.", false)]
    public void IsCorrect_ByFormat(QuestionFormat format, string answer, bool expected)
    {
        var question = format switch
        {
            QuestionFormat.Choice => Question(format, "aunt"),
            QuestionFormat.Typed => Question(format, "I'm here.", "I am here now."),
            _ => Question(format, "My aunt lives in London."),
        };

        grader.IsCorrect(question, answer).ShouldBe(expected);
    }

    [Fact]
    public void IsCorrect_AnyAcceptedAnswer_AndEmptyIsWrong()
    {
        var question = Question(QuestionFormat.Typed, "colour", "color");

        grader.IsCorrect(question, "color").ShouldBeTrue();
        grader.IsCorrect(question, "  ").ShouldBeFalse();
        grader.IsCorrect(question, null).ShouldBeFalse();
    }
}
