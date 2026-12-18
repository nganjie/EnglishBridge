namespace EnglishBridge.Models.Study;

/// <summary>D'où vient une réponse à une carte.</summary>
public enum ReviewOrigin
{
    /// <summary>Notée par l'apprenant pendant la session du jour.</summary>
    Session,

    /// <summary>Élément raté à un test : la carte est notée « À revoir » (spec quiz-tests, Q9).</summary>
    Test,
}
