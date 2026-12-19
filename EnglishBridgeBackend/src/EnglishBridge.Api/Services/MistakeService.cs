using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;
using EnglishBridge.Models.Mistakes;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>Pièges de l'apprenant (spec faux-amis, FA3, FA4) et erreurs fréquentes pour l'IA (FA5).</summary>
public sealed class MistakeService(EnglishBridgeDataContext db, ICurrentUserService user) : IMistakeService
{
    public const int LearnerLimit = 30;
    public const int DefaultFrequentLimit = 50;
    public const int MaxFrequentLimit = 100;

    public async Task<ApiResponse<LearnerMistakesDto>> ListAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<LearnerMistakesDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var query = db.LearnerMistakes.AsNoTracking().Where(m => m.UserId == userId);
        var total = await query.CountAsync(ct);
        var mistakes = await query
            .OrderByDescending(m => m.Occurrences)
            .ThenByDescending(m => m.LastSeenAt)
            .Take(LearnerLimit)
            .Select(m => new LearnerMistakeDto(m.Id, m.Original, m.Correction, m.Explanation, m.Category, m.Source, m.Occurrences, m.LastSeenAt))
            .ToListAsync(ct);
        return ApiResponse<LearnerMistakesDto>.Ok(new LearnerMistakesDto(total, mistakes));
    }

    public async Task<ApiResponse> DismissAsync(Guid id, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse.Fail(AuthErrorCodes.Unauthenticated);
        }

        var deleted = await db.LearnerMistakes.Where(m => m.Id == id && m.UserId == userId).ExecuteDeleteAsync(ct);
        return deleted == 0 ? ApiResponse.Fail(MistakeErrorCodes.NotFound) : ApiResponse.Ok();
    }

    public async Task<ApiResponse<IReadOnlyList<FrequentMistakeDto>>> FrequentAsync(int? limit, CancellationToken ct)
    {
        var take = Math.Clamp(limit ?? DefaultFrequentLimit, 1, MaxFrequentLimit);
        var groups = await db.LearnerMistakes.AsNoTracking()
            .GroupBy(m => new { m.NormalizedOriginal, m.NormalizedCorrection })
            .Select(g => new
            {
                g.Key.NormalizedOriginal,
                g.Key.NormalizedCorrection,
                Learners = g.Count(),
                Occurrences = g.Sum(m => m.Occurrences),
                LastSeenAt = g.Max(m => m.LastSeenAt),
            })
            .OrderByDescending(g => g.Learners)
            .ThenByDescending(g => g.Occurrences)
            .ThenByDescending(g => g.LastSeenAt)
            .Take(take)
            .ToListAsync(ct);
        if (groups.Count == 0)
        {
            return ApiResponse<IReadOnlyList<FrequentMistakeDto>>.Ok([]);
        }

        var originals = groups.Select(g => g.NormalizedOriginal).Distinct().ToList();
        var corrections = groups.Select(g => g.NormalizedCorrection).Distinct().ToList();
        var samples = await db.LearnerMistakes.AsNoTracking()
            .Where(m => originals.Contains(m.NormalizedOriginal) && corrections.Contains(m.NormalizedCorrection))
            .Select(m => new { m.NormalizedOriginal, m.NormalizedCorrection, m.Original, m.Correction, m.Explanation, m.Category, m.LastSeenAt })
            .ToListAsync(ct);
        var covered = await db.Items.AsNoTracking()
            .Where(i => corrections.Contains(i.NormalizedEnglish))
            .Select(i => i.NormalizedEnglish)
            .Distinct()
            .ToListAsync(ct);

        var result = groups.Select(g =>
        {
            var sample = samples
                .Where(s => s.NormalizedOriginal == g.NormalizedOriginal && s.NormalizedCorrection == g.NormalizedCorrection)
                .OrderByDescending(s => s.LastSeenAt)
                .First();
            return new FrequentMistakeDto(
                sample.Original,
                sample.Correction,
                sample.Explanation,
                sample.Category,
                g.Learners,
                g.Occurrences,
                g.LastSeenAt,
                covered.Contains(g.NormalizedCorrection));
        }).ToList();
        return ApiResponse<IReadOnlyList<FrequentMistakeDto>>.Ok(result);
    }
}
