using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Conversations;

/// <summary>Situation de conversation (CI2) : titre et contexte en français, rôle et première réplique de l'IA en anglais.</summary>
public sealed record ConversationScenario(string Id, CefrLevel Level, string Title, string Situation, string Role, string Opening);

/// <summary>Situation telle que la voit l'apprenant (le rôle donné à l'IA reste côté serveur).</summary>
public sealed record ScenarioDto(string Id, CefrLevel Level, string Title, string Situation);

public enum ConversationSpeaker
{
    Assistant,
    Learner,
}

/// <summary>Erreur relevée dans une réplique de l'apprenant (CI4).</summary>
public sealed record ConversationCorrection(string Original, string Correction, string Explanation);

/// <summary>Réplique d'une conversation, stockée en jsonb.</summary>
public sealed record ConversationMessage(ConversationSpeaker Speaker, string Text, IReadOnlyList<ConversationCorrection> Corrections, DateTimeOffset At);

/// <summary>Réponse du partenaire : sa réplique et les corrections de la réplique de l'apprenant.</summary>
public sealed record PartnerReply(string Reply, IReadOnlyList<ConversationCorrection> Corrections);

public sealed record ConversationOptionsDto(bool Available, int RemainingToday, CefrLevel Level, int MaxTurns, int MaxMessageLength, IReadOnlyList<ScenarioDto> Scenarios);

public sealed record StartConversationRequest(string? ScenarioId);

public sealed record SendMessageRequest(string? Text);

public sealed record ConversationDto(
    Guid Id,
    ScenarioDto Scenario,
    CefrLevel Level,
    DateTimeOffset StartedAt,
    bool Ended,
    int LearnerTurns,
    int MaxTurns,
    int RemainingToday,
    IReadOnlyList<ConversationMessage> Messages);

public sealed record ConversationSummaryDto(Guid Id, string ScenarioId, string Title, CefrLevel Level, DateTimeOffset UpdatedAt, bool Ended, int LearnerTurns, int CorrectionCount);

public static class ConversationErrorCodes
{
    public const string InvalidRequest = "conversation.invalid_request";

    public const string NotFound = "conversation.not_found";

    /// <summary>Pas de clé de l'API Anthropic sur ce serveur (CI10).</summary>
    public const string Unavailable = "conversation.unavailable";

    /// <summary>Limite quotidienne de répliques atteinte (CI7).</summary>
    public const string DailyLimit = "conversation.daily_limit";

    /// <summary>Conversation terminée : plus de réplique possible (CI6).</summary>
    public const string Ended = "conversation.ended";

    /// <summary>L'IA n'a pas pu répondre (panne, refus) ; la réplique n'est pas enregistrée.</summary>
    public const string ReplyFailed = "conversation.reply_failed";
}
