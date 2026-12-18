using EnglishBridge.Models.Tests;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Corrige une réponse à une question. Pur.</summary>
public interface IQuestionGrader
{
    /// <summary>
    /// QCM : un des choix attendus ; mots ordonnés et réponses tapées : vérification tolérante de
    /// <see cref="IAnswerChecker"/> contre chaque réponse acceptée. Une réponse vide est fausse.
    /// </summary>
    bool IsCorrect(TestQuestion question, string? answer);
}
