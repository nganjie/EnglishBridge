namespace EnglishBridge.Models.Study;

/// <summary>Codes d'erreur stables de la révision ; l'interface compose le texte affiché.</summary>
public static class StudyErrorCodes
{
    /// <summary>Carte inconnue, d'un autre apprenant, ou dont l'élément n'est plus validé.</summary>
    public const string CardNotFound = "study.card_not_found";

    /// <summary>Carte pas encore due, ou déjà notée entre-temps (double clic, deux onglets).</summary>
    public const string CardNotDue = "study.card_not_due";

    /// <summary>Élément inconnu ou non validé.</summary>
    public const string ItemNotFound = "study.item_not_found";

    /// <summary>Mini-cours inconnu ou non validé.</summary>
    public const string LessonNotFound = "study.lesson_not_found";

    /// <summary>Note absente, ou vérification demandée sur une carte qui n'est pas « produire ».</summary>
    public const string InvalidRequest = "study.invalid_request";
}
