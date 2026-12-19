using EnglishBridge.Models;
using EnglishBridge.Models.Conversations;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Conversations de l'apprenant connecté avec l'IA (spec conversations-ia).</summary>
public interface IConversationService
{
    Task<ApiResponse<ConversationOptionsDto>> OptionsAsync(CancellationToken ct);

    Task<ApiResponse<ConversationDto>> StartAsync(StartConversationRequest request, CancellationToken ct);

    Task<ApiResponse<ConversationDto>> SendAsync(Guid id, SendMessageRequest request, CancellationToken ct);

    Task<ApiResponse<ConversationDto>> EndAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<IReadOnlyList<ConversationSummaryDto>>> HistoryAsync(CancellationToken ct);

    Task<ApiResponse<ConversationDto>> GetAsync(Guid id, CancellationToken ct);
}
