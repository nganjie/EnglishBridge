using EnglishBridge.Models.Writing;

namespace EnglishBridge.Models.Mistakes;

/// <summary>Activité où une erreur a été relevée par l'IA (spec faux-amis, FA2).</summary>
public enum MistakeSource
{
    Writing,
    Conversation,
}

/// <summary>Erreur corrigée par l'IA, avant enregistrement.</summary>
public sealed record MistakeNote(string Original, string Correction, string Explanation, MistakeCategory? Category = null);

/// <summary>Piège de l'apprenant : une erreur qu'il a faite, et combien de fois (FA2, FA3).</summary>
public sealed record LearnerMistakeDto(
    Guid Id,
    string Original,
    string Correction,
    string Explanation,
    MistakeCategory? Category,
    MistakeSource Source,
    int Occurrences,
    DateTimeOffset LastSeenAt);

public sealed record LearnerMistakesDto(int Total, IReadOnlyList<LearnerMistakeDto> Mistakes);

/// <summary>
/// Erreur fréquente, tous apprenants confondus et sans les identifier (FA5) : l'IA s'en sert pour enrichir
/// le domaine « Faux amis et pièges ». <c>Covered</c> : un élément porte déjà la correction.
/// </summary>
public sealed record FrequentMistakeDto(
    string Original,
    string Correction,
    string Explanation,
    MistakeCategory? Category,
    int Learners,
    int Occurrences,
    DateTimeOffset LastSeenAt,
    bool Covered);

public static class MistakeErrorCodes
{
    public const string NotFound = "mistake.not_found";
}
