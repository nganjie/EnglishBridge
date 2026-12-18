using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Révision à la demande : seulement des cartes existantes (éléments déjà vus), jamais de contenu nouveau.
/// Les réponses passent par FSRS comme une révision normale, avec l'origine <see cref="ReviewOrigin.Practice"/>,
/// que la session du jour ne compte pas (spec revision-a-la-demande, A2 à A4).
/// </summary>
public sealed class PracticeService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IFsrsScheduler fsrs,
    IOptions<LearningOptions> options,
    TimeProvider clock) : IPracticeService
{
    public async Task<ApiResponse<PracticeOptionsDto>> GetOptionsAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PracticeOptionsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var seen = await VisibleCards(userId).AsNoTracking()
            .Select(c => new
            {
                c.ItemId,
                c.Item!.ThemeId,
                ThemeName = c.Item.Theme!.Name,
                DomainName = c.Item.Theme.Domain!.Name,
                DomainPosition = c.Item.Theme.Domain.Position,
                ThemePosition = c.Item.Theme.Position,
                c.Item.Level,
            })
            .Distinct()
            .ToListAsync(ct);

        var themes = seen
            .GroupBy(s => new { s.ThemeId, s.ThemeName, s.DomainName, s.DomainPosition, s.ThemePosition, s.Level })
            .OrderBy(g => g.Key.DomainPosition).ThenBy(g => g.Key.ThemePosition).ThenBy(g => g.Key.ThemeName).ThenBy(g => g.Key.Level)
            .Select(g => new PracticeThemeDto(g.Key.ThemeId, g.Key.ThemeName, g.Key.DomainName, g.Key.Level, g.Count()))
            .ToList();
        var levels = seen
            .GroupBy(s => s.Level)
            .OrderBy(g => g.Key)
            .Select(g => new PracticeLevelDto(g.Key, g.Count()))
            .ToList();
        var mistakes = await Mistakes(userId).CountAsync(ct);

        return ApiResponse<PracticeOptionsDto>.Ok(new PracticeOptionsDto(themes, levels, mistakes));
    }

    public async Task<ApiResponse<PracticeSessionDto>> StartAsync(StartPracticeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PracticeSessionDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var cards = VisibleCards(userId).AsNoTracking().Include(c => c.Item!).ThenInclude(i => i.Theme);
        IQueryable<ReviewCard>? selected = request switch
        {
            { Scope: PracticeScope.Theme, ThemeId: { } themeId, Level: { } level } => ByFragility(cards.Where(c => c.Item!.ThemeId == themeId && c.Item.Level == level)),
            { Scope: PracticeScope.Level, Level: { } level } => ByFragility(cards.Where(c => c.Item!.Level == level)),
            { Scope: PracticeScope.Mistakes } => Mistakes(userId, cards)
                .OrderByDescending(c => db.ReviewLogs.Where(l => l.CardId == c.Id).Max(l => l.ReviewedAt))
                .ThenBy(c => c.Id),
            _ => null,
        };
        if (selected is null)
        {
            return ApiResponse<PracticeSessionDto>.Fail(StudyErrorCodes.InvalidRequest);
        }

        var now = clock.GetUtcNow();
        var chosen = await selected.Take(options.Value.PracticeCards).ToListAsync(ct);
        return ApiResponse<PracticeSessionDto>.Ok(new PracticeSessionDto(
            chosen.Select(c => new PracticeCardDto(CardReviews.ToStudyItem(c.Item!), fsrs.ToDto(c, now))).ToList()));
    }

    public async Task<ApiResponse<PracticeAnswerDto>> AnswerAsync(Guid cardId, AnswerCardRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PracticeAnswerDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (request.Rating is not { } rating || !Enum.IsDefined(rating))
        {
            return ApiResponse<PracticeAnswerDto>.Fail(StudyErrorCodes.InvalidRequest);
        }

        var card = await VisibleCards(userId).FirstOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
        {
            return ApiResponse<PracticeAnswerDto>.Fail(StudyErrorCodes.CardNotFound);
        }

        if (card.Reps != request.Reps)
        {
            return ApiResponse<PracticeAnswerDto>.Fail(StudyErrorCodes.CardNotDue);
        }

        db.ReviewLogs.Add(fsrs.Apply(card, rating, clock.GetUtcNow(), ReviewOrigin.Practice, request.DurationMs));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<PracticeAnswerDto>.Fail(StudyErrorCodes.CardNotDue);
        }

        return ApiResponse<PracticeAnswerDto>.Ok(new PracticeAnswerDto(card.State, card.Due));
    }

    /// <summary>Jamais notée d'abord, puis la stabilité la plus faible.</summary>
    private static IQueryable<ReviewCard> ByFragility(IQueryable<ReviewCard> cards)
        => cards.OrderBy(c => c.Stability.HasValue).ThenBy(c => c.Stability).ThenBy(c => c.Item!.English).ThenBy(c => c.Id);

    /// <summary>Cartes dont la dernière réponse, donnée dans la fenêtre des erreurs récentes, était « À revoir » (A3).</summary>
    private IQueryable<ReviewCard> Mistakes(Guid userId, IQueryable<ReviewCard>? cards = null)
    {
        var since = clock.GetUtcNow().AddDays(-options.Value.MistakesDays);
        return (cards ?? VisibleCards(userId)).Where(c => db.ReviewLogs
            .Where(l => l.CardId == c.Id)
            .OrderByDescending(l => l.ReviewedAt).ThenByDescending(l => l.Id)
            .Select(l => l.Rating == ReviewRating.Again && l.ReviewedAt >= since)
            .FirstOrDefault());
    }

    /// <summary>Cartes de l'apprenant dont l'élément est validé, dans un thème et un domaine actifs.</summary>
    private IQueryable<ReviewCard> VisibleCards(Guid userId)
        => db.ReviewCards.Where(c => c.UserId == userId
            && c.Item!.Status == ContentStatus.Validated
            && c.Item.DeletedAt == null
            && c.Item.Theme!.IsActive
            && c.Item.Theme.Domain!.IsActive);
}
