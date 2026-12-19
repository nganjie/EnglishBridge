using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Writing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>Dictée sur les exemples vus et rédactions corrigées par l'IA (spec dictee-ecriture, DE2 à DE9).</summary>
public sealed class WritingService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IWritingCorrector corrector,
    IFsrsScheduler fsrs,
    IOptions<ClaudeOptions> options,
    TimeProvider clock) : IWritingService
{
    public const int DictationLength = 10;
    public const int MaxDictationWords = 12;
    public const int MinWords = 10;
    public const int MaxWords = 300;
    private const int MaxTopicLength = 200;
    private const int MaxTextLength = 4000;
    private const int CandidatePool = 80;
    private const int HistoryLength = 50;

    public async Task<ApiResponse<DictationDto>> DictationAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<DictationDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var seen = db.ReviewCards.Where(c => c.UserId == userId && c.Skill == Skill.Listen).Select(c => c.ItemId);
        var candidates = await db.Items.AsNoTracking()
            .Where(i => seen.Contains(i.Id) && i.Status == ContentStatus.Validated)
            .OrderBy(_ => EF.Functions.Random())
            .Take(CandidatePool)
            .Select(i => new { i.Id, i.Examples })
            .ToListAsync(ct);
        var sentences = candidates
            .SelectMany(c => c.Examples.Select((e, index) => new DictationSentenceDto(c.Id, index, e.English.Trim())))
            .Where(s => WordCount(s.Text) is >= 2 and <= MaxDictationWords)
            .GroupBy(s => s.ItemId)
            .Select(g => g.First())
            .Take(DictationLength)
            .ToList();
        return ApiResponse<DictationDto>.Ok(new DictationDto(sentences));
    }

    public async Task<ApiResponse<DictationResultDto>> CheckDictationAsync(CheckDictationRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<DictationResultDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId && i.Status == ContentStatus.Validated, ct);
        if (item is null || request.ExampleIndex < 0 || request.ExampleIndex >= item.Examples.Count)
        {
            return ApiResponse<DictationResultDto>.Fail(WritingErrorCodes.NotFound);
        }

        var example = item.Examples[request.ExampleIndex];
        var (correct, expected, given) = DictationDiff.Compare(example.English, request.Answer);
        if (!correct && await db.ReviewCards.FirstOrDefaultAsync(c => c.UserId == userId && c.ItemId == item.Id && c.Skill == Skill.Listen, ct) is { } card)
        {
            db.ReviewLogs.Add(fsrs.Apply(card, ReviewRating.Again, clock.GetUtcNow(), ReviewOrigin.Writing));
            await db.SaveChangesAsync(ct);
        }

        return ApiResponse<DictationResultDto>.Ok(new DictationResultDto(correct, example.English, example.French, expected, given));
    }

    public async Task<ApiResponse<WritingOptionsDto>> OptionsAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<WritingOptionsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var level = await LevelAsync(userId, ct);
        return ApiResponse<WritingOptionsDto>.Ok(new WritingOptionsDto(
            options.Value.IsConfigured,
            await RemainingAsync(userId, ct),
            level,
            WritingPrompts.For(level)));
    }

    public async Task<ApiResponse<WritingDto>> SubmitAsync(SubmitWritingRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<WritingDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var prompt = request.PromptId is { Length: > 0 } promptId ? WritingPrompts.Find(promptId) : null;
        if (request.PromptId is { Length: > 0 } && prompt is null)
        {
            return Invalid("Sujet inconnu.");
        }

        var topic = prompt?.Title ?? request.Topic?.Trim();
        if (string.IsNullOrWhiteSpace(topic) || topic.Length > MaxTopicLength)
        {
            return Invalid("Choisis un sujet ou écris le tien (200 caractères au plus).");
        }

        var text = request.Text?.Trim() ?? string.Empty;
        var words = WordCount(text);
        if (words < MinWords || words > MaxWords || text.Length > MaxTextLength)
        {
            return Invalid($"Le texte doit faire entre {MinWords} et {MaxWords} mots.");
        }

        if (!options.Value.IsConfigured)
        {
            return ApiResponse<WritingDto>.Fail(WritingErrorCodes.Unavailable);
        }

        var remaining = await RemainingAsync(userId, ct);
        if (remaining <= 0)
        {
            return ApiResponse<WritingDto>.Fail(WritingErrorCodes.DailyLimit);
        }

        var level = await LevelAsync(userId, ct);
        var correction = await corrector.CorrectAsync(prompt is null ? topic : $"{prompt.Title} — {prompt.Instructions}", text, level, ct);
        if (correction is null)
        {
            return ApiResponse<WritingDto>.Fail(WritingErrorCodes.CorrectionFailed);
        }

        var now = clock.GetUtcNow();
        var writing = new Writing
        {
            UserId = userId,
            PromptId = prompt?.Id,
            Topic = topic,
            Text = text,
            WordCount = words,
            Correction = correction,
            MistakeCount = correction.Mistakes.Count,
            CreatedAt = now,
        };
        db.Writings.Add(writing);
        await SendMistakesToRevisionAsync(userId, correction, now, ct);
        await db.SaveChangesAsync(ct);
        return ApiResponse<WritingDto>.Ok(ToDto(writing, remaining - 1));
    }

    public async Task<ApiResponse<IReadOnlyList<WritingSummaryDto>>> HistoryAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<IReadOnlyList<WritingSummaryDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var list = await db.Writings.AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .Take(HistoryLength)
            .Select(w => new WritingSummaryDto(w.Id, w.CreatedAt, w.Topic, w.WordCount, w.MistakeCount))
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<WritingSummaryDto>>.Ok(list);
    }

    public async Task<ApiResponse<WritingDto>> GetAsync(Guid id, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<WritingDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var writing = await db.Writings.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId, ct);
        return writing is null
            ? ApiResponse<WritingDto>.Fail(WritingErrorCodes.NotFound)
            : ApiResponse<WritingDto>.Ok(ToDto(writing, await RemainingAsync(userId, ct)));
    }

    /// <summary>DE7 : une correction qui est exactement un élément publié renvoie sa carte « produire » en révision.</summary>
    private async Task SendMistakesToRevisionAsync(Guid userId, WritingCorrection correction, DateTimeOffset now, CancellationToken ct)
    {
        var keys = correction.Mistakes
            .Select(m => TextNormalization.Normalize(m.Correction))
            .Where(k => k.Length > 0)
            .Distinct()
            .ToList();
        if (keys.Count == 0)
        {
            return;
        }

        var itemIds = db.Items.Where(i => keys.Contains(i.NormalizedEnglish) && i.Status == ContentStatus.Validated).Select(i => i.Id);
        var cards = await db.ReviewCards.Where(c => c.UserId == userId && c.Skill == Skill.Produce && itemIds.Contains(c.ItemId)).ToListAsync(ct);
        foreach (var card in cards)
        {
            db.ReviewLogs.Add(fsrs.Apply(card, ReviewRating.Again, now, ReviewOrigin.Writing));
        }
    }

    private async Task<int> RemainingAsync(Guid userId, CancellationToken ct)
    {
        var dayStart = StudyDay.Start(clock.GetUtcNow(), null);
        var used = await db.Writings.CountAsync(w => w.UserId == userId && w.CreatedAt >= dayStart, ct);
        return Math.Max(0, options.Value.DailyCorrections - used);
    }

    /// <summary>Niveau travaillé : le premier niveau non validé au-dessus du niveau de départ.</summary>
    private async Task<CefrLevel> LevelAsync(Guid userId, CancellationToken ct)
    {
        var gate = await LevelGates.GateAsync(db, userId, ct);
        if (gate.Frontier is { } frontier)
        {
            return frontier;
        }

        var validated = await LevelGates.ValidatedLevelsAsync(db, userId, ct);
        var highest = validated.Count > 0 ? validated.Max() : gate.Start;
        return highest >= gate.Start ? highest : gate.Start;
    }

    private static int WordCount(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static WritingDto ToDto(Writing w, int remaining) => new(w.Id, w.CreatedAt, w.Topic, w.Text, w.Correction, remaining);

    private static ApiResponse<WritingDto> Invalid(string message) => ApiResponse<WritingDto>.Fail(WritingErrorCodes.InvalidRequest, message);
}
