namespace EnglishBridge.Models.Study;

/// <summary>D'où vient une réponse à une carte.</summary>
public enum ReviewOrigin
{
    /// <summary>Notée par l'apprenant pendant la session du jour.</summary>
    Session,

    /// <summary>Élément raté à un test : la carte est notée « À revoir » (spec quiz-tests, Q9).</summary>
    Test,

    /// <summary>Révision à la demande : hors quota du jour (spec revision-a-la-demande, A4).</summary>
    Practice,

    /// <summary>Dictée ou rédaction (spec dictee-ecriture, DE4, DE7).</summary>
    Writing,

    /// <summary>Conversation avec l'IA (spec conversations-ia, CI8).</summary>
    Chat,
}
