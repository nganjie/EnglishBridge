namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Vérification tolérante d'une réponse tapée (spec revision-fsrs, R8). Pure.</summary>
public interface IAnswerChecker
{
    /// <summary>
    /// Vrai si <paramref name="answer"/> correspond à l'une des formes de <paramref name="expected"/>
    /// (variantes séparées par « / »), aux différences tolérées près.
    /// </summary>
    bool IsCorrect(string answer, string expected);
}
