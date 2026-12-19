using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;
using EnglishBridge.Models.Challenges;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Défis de la semaine et résultat de la précédente, calculés à partir de l'activité déjà enregistrée
/// (spec defis-hebdomadaires, DH4 à DH7).
/// </summary>
public sealed class ChallengeService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IOptions<ClaudeOptions> options,
    TimeProvider clock) : IChallengeService
{
    private const int WeekDays = 7;

    public async Task<ApiResponse<WeeklyChallengesDto>> GetAsync(string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<WeeklyChallengesDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var zone = DashboardCalculator.Zone(timeZone);
        var today = DashboardCalculator.LocalDay(clock.GetUtcNow(), zone);
        var weekStart = WeeklyChallenges.WeekStart(today);
        var level = await LevelGates.WorkingLevelAsync(db, userId, ct);
        var available = options.Value.IsConfigured;

        var current = await ChallengesAsync(userId, zone, weekStart, level, available, ct);
        var previous = await ChallengesAsync(userId, zone, weekStart.AddDays(-WeekDays), level, available, ct);
        var weekEnd = weekStart.AddDays(WeekDays - 1);
        return ApiResponse<WeeklyChallengesDto>.Ok(new WeeklyChallengesDto(
            weekStart,
            weekEnd,
            weekEnd.DayNumber - today.DayNumber + 1,
            current,
            previous.Count(c => c.Completed)));
    }

    private async Task<IReadOnlyList<ChallengeDto>> ChallengesAsync(
        Guid userId,
        TimeZoneInfo zone,
        DateOnly weekStart,
        CefrLevel level,
        bool available,
        CancellationToken ct)
    {
        var plan = WeeklyChallenges.Plan(level, weekStart);
        var from = StartOf(weekStart, zone);
        var to = StartOf(weekStart.AddDays(WeekDays), zone);

        var conversations = await db.Conversations.AsNoTracking()
            .Where(c => c.UserId == userId && c.UpdatedAt >= from)
            .Select(c => new { c.ScenarioId, c.Messages })
            .ToListAsync(ct);
        var learnerMessages = conversations
            .Select(c => new { c.ScenarioId, At = c.Messages.Where(m => m.Speaker == ConversationSpeaker.Learner && m.At >= from && m.At < to).Select(m => m.At).ToList() })
            .ToList();
        var turns = learnerMessages.Where(c => c.ScenarioId == plan.Scenario.Id).Select(c => c.At.Count).DefaultIfEmpty(0).Max();

        var writings = await db.Writings.AsNoTracking()
            .Where(w => w.UserId == userId && w.CreatedAt >= from && w.CreatedAt < to)
            .Select(w => new { w.PromptId, w.WordCount, w.CreatedAt })
            .ToListAsync(ct);
        var words = writings.Where(w => w.PromptId == plan.Prompt.Id).Select(w => w.WordCount).DefaultIfEmpty(0).Max();

        var reviews = await db.ReviewLogs.AsNoTracking()
            .Where(l => l.ReviewedAt >= from && l.ReviewedAt < to)
            .Join(db.ReviewCards.Where(c => c.UserId == userId), l => l.CardId, c => c.Id, (l, _) => l.ReviewedAt)
            .ToListAsync(ct);
        var tests = await db.TestResults.AsNoTracking()
            .Where(r => r.UserId == userId && r.CompletedAt >= from && r.CompletedAt < to)
            .Select(r => r.CompletedAt!.Value)
            .ToListAsync(ct);
        var days = reviews
            .Concat(tests)
            .Concat(writings.Select(w => w.CreatedAt))
            .Concat(learnerMessages.SelectMany(c => c.At))
            .Select(at => DashboardCalculator.LocalDay(at, zone))
            .Distinct()
            .Count();

        return
        [
            WeeklyChallenges.Conversation(plan, turns, available),
            WeeklyChallenges.Writing(plan, words, available),
            WeeklyChallenges.Regularity(plan, days),
        ];
    }

    /// <summary>Minuit du jour donné dans le fuseau de l'apprenant.</summary>
    private static DateTimeOffset StartOf(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
