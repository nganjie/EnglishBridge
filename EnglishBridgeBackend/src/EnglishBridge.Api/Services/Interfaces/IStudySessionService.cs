using EnglishBridge.Models;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>
/// Session quotidienne de l'apprenant connecté (spec revision-fsrs, R3 à R9). La file n'est pas mémorisée :
/// elle est recalculée à chaque appel. <c>timeZone</c> est un fuseau IANA ; UTC s'il est absent ou inconnu.
/// </summary>
public interface IStudySessionService
{
    /// <summary>Compteurs du jour et étape suivante.</summary>
    Task<ApiResponse<StudySessionDto>> GetAsync(string? timeZone, CancellationToken ct);

    /// <summary>Session du jour d'un apprenant donné : compteurs pour le rappel (spec rappels, N6, N7).</summary>
    Task<StudySessionDto> ForUserAsync(Guid userId, string? timeZone, CancellationToken ct);

    /// <summary>Présentation vue : crée les cartes « reconnaître » et « produire » de l'élément (sans effet la seconde fois).</summary>
    Task<ApiResponse<StudySessionDto>> MarkSeenAsync(Guid itemId, string? timeZone, CancellationToken ct);

    /// <summary>Mini-cours présenté : il ne l'est plus automatiquement (sans effet la seconde fois).</summary>
    Task<ApiResponse<StudySessionDto>> MarkLessonSeenAsync(Guid lessonId, string? timeZone, CancellationToken ct);

    /// <summary>Note une carte avec FSRS et écrit le journal ; <c>study.card_not_due</c> si elle n'est pas due ou déjà notée.</summary>
    Task<ApiResponse<StudySessionDto>> AnswerAsync(Guid cardId, AnswerCardRequest request, string? timeZone, CancellationToken ct);

    /// <summary>Corrige la réponse tapée d'une carte « produire », sans rien enregistrer.</summary>
    Task<ApiResponse<CheckAnswerDto>> CheckAsync(Guid cardId, CheckAnswerRequest request, CancellationToken ct);
}
