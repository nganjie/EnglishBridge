using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Lit l'historique de l'apprenant (réponses, cartes, passages) et le catalogue validé, puis calcule
/// le tableau de bord en mémoire : les jours dépendent du fuseau (plan tableau-de-bord, écart 1).
/// </summary>
public sealed class DashboardService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IOptions<LearningOptions> learningOptions,
    IOptions<TestsOptions> testsOptions,
    TimeProvider clock) : IDashboardService
{
    private const int PeriodDays = 30;
    private const int WeekDays = 7;
    private const int ActivityWeeks = 12;
    private const int WeakItemCount = 10;
    private const int WeekFocusCount = 3;

    public async Task<ApiResponse<DashboardDto>> GetDashboardAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<DashboardDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        return ApiResponse<DashboardDto>.Ok(await ForUserAsync(userId, timeZone, ct));
    }

    public async Task<DashboardDto> ForUserAsync(Guid userId, string? timeZone, CancellationToken ct)
    {
        var zone = DashboardCalculator.Zone(timeZone);
        var now = clock.GetUtcNow();
        var today = DashboardCalculator.LocalDay(now, zone);
        var history = await LoadHistoryAsync(userId, zone, ct);
        var catalog = await LoadCatalogAsync(userId, now, ct);
        var startingLevel = await db.Users.Where(u => u.Id == userId).Select(u => u.StartingLevel).FirstAsync(ct);
        var validatedLevels = await LevelGates.ValidatedLevelsAsync(db, userId, ct);

        var (current, record) = DashboardCalculator.Streaks(history.ActivityDays, today);
        var acquiredAt = DashboardCalculator.AcquiredAt(
            history.Answers.Where(a => CardReviews.CountsForMastery(a.Skill)).Select(a => new CardAnswer(a.CardId, a.ItemId, a.At, a.StabilityAfter)),
            learningOptions.Value.AcquiredDays);
        var weak = await WeakItemsAsync(history, catalog, today, ct);

        var weekStart = today.AddDays(-(WeekDays - 1));
        var weekAnswers = history.Answers.Where(a => a.Day >= weekStart).ToList();
        var week = new WeekSummaryDto(
            weekAnswers.Count,
            history.FirstSeen.Values.Count(d => d >= weekStart),
            acquiredAt.Count(p => DashboardCalculator.LocalDay(p.Value, zone) >= weekStart
                && catalog.States.GetValueOrDefault(p.Key) is MasteryState.Acquired or MasteryState.Mastered),
            StudySeconds(history, weekStart, today),
            history.ActivityDays.Count(d => d >= weekStart),
            weak.Take(WeekFocusCount).ToList());

        var periodStart = today.AddDays(-(PeriodDays - 1));
        var quizzes = history.Attempts
            .Where(a => a.Kind == TestKind.SessionQuiz && a.Day >= periodStart)
            .Select(a => a.Score)
            .ToList();
        var activityStart = MondayOf(today).AddDays(-7 * (ActivityWeeks - 1));
        var activityCounts = history.Answers.Select(a => a.Day)
            .Concat(history.Attempts.Select(a => a.Day))
            .CountBy(d => d)
            .ToDictionary();

        return new DashboardDto(
            current,
            record,
            history.ActivityDays.Contains(today),
            DashboardCalculator.Standing(catalog.LevelCounts(), startingLevel, testsOptions.Value.AcquiredShare, validatedLevels),
            week,
            Period(history, periodStart, today),
            Period(history, periodStart.AddDays(-PeriodDays), periodStart.AddDays(-1)),
            quizzes.Count == 0 ? null : (int)Math.Round(quizzes.Average()),
            Days(periodStart, today, history.Answers.Where(a => a.Origin == ReviewOrigin.Session).CountBy(a => a.Day).ToDictionary()),
            Days(activityStart, today, activityCounts),
            catalog.Words());
    }

    public async Task<ApiResponse<ProgressSummaryDto>> GetSummaryAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ProgressSummaryDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var zone = DashboardCalculator.Zone(timeZone);
        var now = clock.GetUtcNow();
        var today = DashboardCalculator.LocalDay(now, zone);
        var history = await LoadHistoryAsync(userId, zone, ct);
        var catalog = await LoadCatalogAsync(userId, now, ct);
        return ApiResponse<ProgressSummaryDto>.Ok(new ProgressSummaryDto(
            DashboardCalculator.Streaks(history.ActivityDays, today).Current,
            history.ActivityDays.Contains(today),
            catalog.States.Values.Count(s => s is MasteryState.Acquired or MasteryState.Mastered)));
    }

    public async Task<ApiResponse<IReadOnlyList<DomainProgressDto>>> GetDomainsAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<IReadOnlyList<DomainProgressDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var catalog = await LoadCatalogAsync(userId, clock.GetUtcNow(), ct);
        var themes = await db.Themes.AsNoTracking()
            .Where(t => t.IsActive && t.Domain!.IsActive)
            .OrderBy(t => t.Domain!.Position).ThenBy(t => t.Domain!.Name).ThenBy(t => t.Position).ThenBy(t => t.Name)
            .Select(t => new { t.Id, t.Name, t.DomainId, DomainName = t.Domain!.Name })
            .ToListAsync(ct);
        var passed = (await db.TestResults.AsNoTracking()
                .Where(r => r.UserId == userId && r.Kind == TestKind.ThemeEnd && r.Passed && r.ThemeId != null && r.Level != null)
                .Select(r => new { ThemeId = r.ThemeId!.Value, Level = r.Level!.Value })
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet();
        var share = testsOptions.Value.AcquiredShare;
        var itemsByTheme = catalog.Items.ToLookup(i => i.ThemeId);

        var domains = themes
            .GroupBy(t => (t.DomainId, t.DomainName))
            .Select(domain =>
            {
                var summaries = domain.Select(theme =>
                {
                    var items = itemsByTheme[theme.Id].ToList();
                    var levels = items.GroupBy(i => i.Level).OrderBy(g => g.Key).ToList();
                    var validated = levels
                        .Where(g => passed.Contains(new { ThemeId = theme.Id, Level = g.Key })
                            && DashboardCalculator.Percent(g.Count(catalog.IsAcquired), g.Count()) >= share)
                        .Select(g => g.Key)
                        .ToList();
                    var acquired = items.Count(catalog.IsAcquired);
                    var levelList = levels.Select(g => g.Key).ToList();
                    return new ThemeProgressSummaryDto(
                        theme.Id,
                        theme.Name,
                        items.Count,
                        acquired,
                        DashboardCalculator.Percent(acquired, items.Count),
                        levelList,
                        validated,
                        levelList.Count == 0 ? null : levelList.FirstOrDefault(l => !validated.Contains(l), levelList[^1]));
                }).ToList();
                var itemCount = summaries.Sum(s => s.ItemCount);
                var acquiredCount = summaries.Sum(s => s.AcquiredCount);
                return new DomainProgressDto(
                    domain.Key.DomainId,
                    domain.Key.DomainName,
                    itemCount,
                    acquiredCount,
                    DashboardCalculator.Percent(acquiredCount, itemCount),
                    summaries.Count(s => s.ValidatedLevels.Count > 0),
                    summaries);
            })
            .ToList();
        return ApiResponse<IReadOnlyList<DomainProgressDto>>.Ok(domains);
    }

    public async Task<ApiResponse<IReadOnlyList<WeakItemDto>>> GetWeakItemsAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<IReadOnlyList<WeakItemDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var zone = DashboardCalculator.Zone(timeZone);
        var now = clock.GetUtcNow();
        var history = await LoadHistoryAsync(userId, zone, ct);
        var catalog = await LoadCatalogAsync(userId, now, ct);
        return ApiResponse<IReadOnlyList<WeakItemDto>>.Ok(await WeakItemsAsync(history, catalog, DashboardCalculator.LocalDay(now, zone), ct));
    }

    /// <summary>Les éléments visibles les plus ratés sur 30 jours, puis les plus oubliés (T9).</summary>
    private async Task<IReadOnlyList<WeakItemDto>> WeakItemsAsync(History history, Catalog catalog, DateOnly today, CancellationToken ct)
    {
        var periodStart = today.AddDays(-(PeriodDays - 1));
        var ranked = history.Answers
            .Where(a => a.Rating == ReviewRating.Again && a.Day >= periodStart && catalog.States.ContainsKey(a.ItemId))
            .CountBy(a => a.ItemId)
            .Select(p => (ItemId: p.Key, Errors: p.Value, Lapses: catalog.Lapses.GetValueOrDefault(p.Key)))
            .ToList();
        if (ranked.Count == 0)
        {
            return [];
        }

        var ids = ranked.Select(r => r.ItemId).ToList();
        var details = await db.Items.AsNoTracking()
            .Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.English, i.French, i.ThemeId, ThemeName = i.Theme!.Name, i.Level })
            .ToDictionaryAsync(i => i.Id, ct);
        return ranked
            .OrderByDescending(r => r.Errors)
            .ThenByDescending(r => r.Lapses)
            .ThenBy(r => details[r.ItemId].English, StringComparer.OrdinalIgnoreCase)
            .Take(WeakItemCount)
            .Select(r =>
            {
                var item = details[r.ItemId];
                return new WeakItemDto(item.Id, item.English, item.French, item.ThemeId, item.ThemeName, item.Level, r.Errors, r.Lapses, catalog.States[r.ItemId]);
            })
            .ToList();
    }

    private static PeriodStatsDto Period(History history, DateOnly from, DateOnly to)
    {
        var session = history.Answers.Where(a => a.Origin == ReviewOrigin.Session && a.Day >= from && a.Day <= to).ToList();
        return new PeriodStatsDto(
            session.Count,
            session.Count == 0 ? null : session.Count(a => a.Rating != ReviewRating.Again) * 100 / session.Count,
            history.FirstSeen.Values.Count(d => d >= from && d <= to),
            StudySeconds(history, from, to));
    }

    private static int StudySeconds(History history, DateOnly from, DateOnly to)
        => DashboardCalculator.StudySeconds(
            history.Answers.Where(a => a.Day >= from && a.Day <= to).Select(a => a.DurationMs),
            history.Attempts.Where(a => a.Day >= from && a.Day <= to).Select(a => (a.Start, a.End)));

    private static List<DayCountDto> Days(DateOnly from, DateOnly to, IReadOnlyDictionary<DateOnly, int> counts)
    {
        var days = new List<DayCountDto>();
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            days.Add(new DayCountDto(day, counts.GetValueOrDefault(day)));
        }

        return days;
    }

    private static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    private async Task<History> LoadHistoryAsync(Guid userId, TimeZoneInfo zone, CancellationToken ct)
    {
        var answers = (await db.ReviewLogs.AsNoTracking()
                .Join(db.ReviewCards.Where(c => c.UserId == userId), l => l.CardId, c => c.Id, (l, c) => new
                {
                    l.CardId, c.ItemId, c.Skill, l.ReviewedAt, l.Rating, l.DurationMs, l.Origin, l.StabilityAfter,
                })
                .ToListAsync(ct))
            .Select(a => new Answer(a.CardId, a.ItemId, a.Skill, a.ReviewedAt, DashboardCalculator.LocalDay(a.ReviewedAt, zone), a.Rating, a.DurationMs, a.Origin, a.StabilityAfter))
            .ToList();
        var attempts = (await db.TestResults.AsNoTracking()
                .Where(r => r.UserId == userId && r.CompletedAt != null && r.Score != null)
                .Select(r => new { r.Kind, r.StartedAt, CompletedAt = r.CompletedAt!.Value, Score = r.Score!.Value })
                .ToListAsync(ct))
            .Select(r => new Attempt(r.Kind, r.StartedAt, r.CompletedAt, DashboardCalculator.LocalDay(r.CompletedAt, zone), r.Score))
            .ToList();
        var firstSeen = answers.GroupBy(a => a.ItemId).ToDictionary(g => g.Key, g => g.Min(a => a.Day));
        var days = answers.Select(a => a.Day).Concat(attempts.Select(a => a.Day)).ToHashSet();
        return new History(answers, attempts, firstSeen, days);
    }

    private async Task<Catalog> LoadCatalogAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var items = await db.Items.AsNoTracking()
            .Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive)
            .Select(i => new CatalogItem(i.Id, i.ThemeId, i.Level))
            .ToListAsync(ct);
        var cards = await db.ReviewCards.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new { c.ItemId, c.Skill, c.Stability, c.Due, c.Lapses })
            .ToListAsync(ct);
        var byItem = cards.ToLookup(c => c.ItemId);
        var settings = learningOptions.Value;
        var states = items.ToDictionary(i => i.Id, i => CardReviews.StateOf(byItem[i.Id].Where(c => CardReviews.CountsForMastery(c.Skill)).Select(c => c.Stability).ToList(), settings));
        var due = items.Where(i => byItem[i.Id].Any(c => c.Due <= now)).Select(i => i.Id).ToHashSet();
        var lapses = byItem.ToDictionary(g => g.Key, g => g.Sum(c => c.Lapses));
        return new Catalog(items, states, due, lapses);
    }

    private sealed record Answer(Guid CardId, Guid ItemId, Skill Skill, DateTimeOffset At, DateOnly Day, ReviewRating Rating, int? DurationMs, ReviewOrigin Origin, double StabilityAfter);

    private sealed record Attempt(TestKind Kind, DateTimeOffset Start, DateTimeOffset End, DateOnly Day, int Score);

    private sealed record History(List<Answer> Answers, List<Attempt> Attempts, Dictionary<Guid, DateOnly> FirstSeen, HashSet<DateOnly> ActivityDays);

    private sealed record CatalogItem(Guid Id, Guid ThemeId, CefrLevel Level);

    private sealed record Catalog(List<CatalogItem> Items, Dictionary<Guid, MasteryState> States, HashSet<Guid> Due, Dictionary<Guid, int> Lapses)
    {
        public bool IsAcquired(CatalogItem item) => States[item.Id] is MasteryState.Acquired or MasteryState.Mastered;

        public WordCountsDto Words()
        {
            int mastered = 0, acquired = 0, learning = 0, due = 0, fresh = 0;
            foreach (var (id, state) in States)
            {
                if (state == MasteryState.New)
                {
                    fresh++;
                }
                else if (Due.Contains(id))
                {
                    due++;
                }
                else if (state == MasteryState.Mastered)
                {
                    mastered++;
                }
                else if (state == MasteryState.Acquired)
                {
                    acquired++;
                }
                else
                {
                    learning++;
                }
            }

            return new WordCountsDto(mastered, acquired, learning, due, fresh);
        }

        public List<LevelCount> LevelCounts()
            => Items.GroupBy(i => i.Level)
                .Select(g => new LevelCount(g.Key, g.Count(), g.Count(IsAcquired), g.Count(i => States[i.Id] != MasteryState.New)))
                .ToList();
    }
}
