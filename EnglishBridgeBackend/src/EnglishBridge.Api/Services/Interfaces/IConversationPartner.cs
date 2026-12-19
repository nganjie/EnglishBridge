using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Partenaire de conversation joué par l'IA (spec conversations-ia, CI3 à CI5).</summary>
public interface IConversationPartner
{
    /// <summary>
    /// Répond à la dernière réplique de l'apprenant (dernier message de <paramref name="messages"/>) et la corrige.
    /// <paramref name="closing"/> demande à l'IA de conclure. Null si l'IA n'a pas pu répondre.
    /// </summary>
    Task<PartnerReply?> ReplyAsync(ConversationScenario scenario, CefrLevel level, IReadOnlyList<ConversationMessage> messages, bool closing, CancellationToken ct);
}
