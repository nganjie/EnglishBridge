using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>Conversations avec l'IA sur des situations réelles (spec conversations-ia, CI1 à CI10).</summary>
public sealed class ConversationService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IConversationPartner partner,
    IFsrsScheduler fsrs,
    IOptions<ClaudeOptions> options,
    IPlatformSettingsService platformSettings,
    TimeProvider clock) : IConversationService
{
    public const int MaxTurns = 20;
    public const int MaxMessageLength = 500;
    private const int HistoryLength = 50;

    public async Task<ApiResponse<ConversationOptionsDto>> OptionsAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ConversationOptionsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var level = await LevelGates.WorkingLevelAsync(db, userId, ct);
        return ApiResponse<ConversationOptionsDto>.Ok(new ConversationOptionsDto(
            options.Value.IsConfigured,
            await RemainingAsync(userId, ct),
            level,
            MaxTurns,
            MaxMessageLength,
            ConversationScenarios.All.Select(ConversationScenarios.ToDto).ToList()));
    }

    public async Task<ApiResponse<ConversationDto>> StartAsync(StartConversationRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ConversationDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (request.ScenarioId is not { Length: > 0 } scenarioId || ConversationScenarios.Find(scenarioId) is not { } scenario)
        {
            return Invalid("Situation inconnue.");
        }

        if (!options.Value.IsConfigured)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.Unavailable);
        }

        var now = clock.GetUtcNow();
        var working = await LevelGates.WorkingLevelAsync(db, userId, ct);
        var conversation = new Conversation
        {
            UserId = userId,
            ScenarioId = scenario.Id,
            Level = scenario.Level > working ? scenario.Level : working,
            StartedAt = now,
            UpdatedAt = now,
            Messages = [new ConversationMessage(ConversationSpeaker.Assistant, scenario.Opening, [], now)],
        };
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(ct);
        return ApiResponse<ConversationDto>.Ok(ToDto(conversation, await RemainingAsync(userId, ct)));
    }

    public async Task<ApiResponse<ConversationDto>> SendAsync(Guid id, SendMessageRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ConversationDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var text = request.Text?.Trim() ?? string.Empty;
        if (text.Length == 0 || text.Length > MaxMessageLength)
        {
            return Invalid($"La réplique doit faire entre 1 et {MaxMessageLength} caractères.");
        }

        var conversation = await db.Conversations.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        if (conversation is null || ConversationScenarios.Find(conversation.ScenarioId) is not { } scenario)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.NotFound);
        }

        if (conversation.Ended)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.Ended);
        }

        if (!options.Value.IsConfigured)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.Unavailable);
        }

        var remaining = await RemainingAsync(userId, ct);
        if (remaining <= 0)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.DailyLimit);
        }

        var now = clock.GetUtcNow();
        var closing = conversation.LearnerTurns + 1 >= MaxTurns;
        var messages = conversation.Messages.Append(new ConversationMessage(ConversationSpeaker.Learner, text, [], now)).ToList();
        var reply = await partner.ReplyAsync(scenario, conversation.Level, messages, closing, ct);
        if (reply is null)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.ReplyFailed);
        }

        messages[^1] = messages[^1] with { Corrections = reply.Corrections };
        messages.Add(new ConversationMessage(ConversationSpeaker.Assistant, reply.Reply, [], clock.GetUtcNow()));
        conversation.Messages = messages;
        conversation.LearnerTurns++;
        conversation.CorrectionCount += reply.Corrections.Count;
        conversation.UpdatedAt = now;
        conversation.Ended = closing;
        await MistakeRevision.ApplyAsync(db, fsrs, userId, [.. reply.Corrections.Select(c => new MistakeNote(c.Original, c.Correction, c.Explanation))], now, ReviewOrigin.Chat, MistakeSource.Conversation, ct);
        await db.SaveChangesAsync(ct);
        return ApiResponse<ConversationDto>.Ok(ToDto(conversation, remaining - 1));
    }

    public async Task<ApiResponse<ConversationDto>> EndAsync(Guid id, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ConversationDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var conversation = await db.Conversations.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        if (conversation is null)
        {
            return ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.NotFound);
        }

        if (!conversation.Ended)
        {
            conversation.Ended = true;
            conversation.UpdatedAt = clock.GetUtcNow();
            await db.SaveChangesAsync(ct);
        }

        return ApiResponse<ConversationDto>.Ok(ToDto(conversation, await RemainingAsync(userId, ct)));
    }

    public async Task<ApiResponse<IReadOnlyList<ConversationSummaryDto>>> HistoryAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<IReadOnlyList<ConversationSummaryDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var rows = await db.Conversations.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAt)
            .Take(HistoryLength)
            .Select(c => new { c.Id, c.ScenarioId, c.Level, c.UpdatedAt, c.Ended, c.LearnerTurns, c.CorrectionCount })
            .ToListAsync(ct);
        IReadOnlyList<ConversationSummaryDto> list = rows
            .Select(c => new ConversationSummaryDto(
                c.Id,
                c.ScenarioId,
                ConversationScenarios.Find(c.ScenarioId)?.Title ?? c.ScenarioId,
                c.Level,
                c.UpdatedAt,
                c.Ended,
                c.LearnerTurns,
                c.CorrectionCount))
            .ToList();
        return ApiResponse<IReadOnlyList<ConversationSummaryDto>>.Ok(list);
    }

    public async Task<ApiResponse<ConversationDto>> GetAsync(Guid id, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ConversationDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var conversation = await db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        return conversation is null || ConversationScenarios.Find(conversation.ScenarioId) is null
            ? ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.NotFound)
            : ApiResponse<ConversationDto>.Ok(ToDto(conversation, await RemainingAsync(userId, ct)));
    }

    /// <summary>Répliques envoyées aujourd'hui (jour UTC, comme la rédaction), toutes conversations confondues.</summary>
    private async Task<int> RemainingAsync(Guid userId, CancellationToken ct)
    {
        var dayStart = StudyDay.Start(clock.GetUtcNow(), null);
        var today = await db.Conversations.AsNoTracking()
            .Where(c => c.UserId == userId && c.UpdatedAt >= dayStart)
            .Select(c => c.Messages)
            .ToListAsync(ct);
        var used = today.Sum(m => m.Count(x => x.Speaker == ConversationSpeaker.Learner && x.At >= dayStart));
        return Math.Max(0, (await platformSettings.GetLimitsAsync(ct)).DailyConversationMessages - used);
    }

    private static ConversationDto ToDto(Conversation c, int remaining) => new(
        c.Id,
        ConversationScenarios.ToDto(ConversationScenarios.Find(c.ScenarioId)!),
        c.Level,
        c.StartedAt,
        c.Ended,
        c.LearnerTurns,
        MaxTurns,
        remaining,
        c.Messages);

    private static ApiResponse<ConversationDto> Invalid(string message) => ApiResponse<ConversationDto>.Fail(ConversationErrorCodes.InvalidRequest, message);
}
