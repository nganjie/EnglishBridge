using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services;

public sealed class QuestionGrader(IAnswerChecker checker) : IQuestionGrader
{
    public bool IsCorrect(TestQuestion question, string? answer)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (string.IsNullOrWhiteSpace(answer))
        {
            return false;
        }

        return question.Format == QuestionFormat.Choice
            ? question.Answers.Any(a => string.Equals(a.Trim(), answer.Trim(), StringComparison.OrdinalIgnoreCase))
            : question.Answers.Any(a => checker.IsCorrect(answer, a));
    }
}
