using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed class LevelService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IQuestionBuilder builder,
    ITestService tests,
    IPlacementService placement,
    IOptions<TestsOptions> testsOptions,
    IOptions<LearningOptions> learningOptions,
    TimeProvider clock) : ILevelService
{
    private const int DistractorPool = 200;

    public async Task<ApiResponse<TestsOverviewDto>> GetOverviewAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestsOverviewDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var start = await StartingLevelAsync(userId, ct);
        return ApiResponse<TestsOverviewDto>.Ok(new TestsOverviewDto(start, await placement.StateAsync(userId, ct), await StatusesAsync(userId, ct)));
    }

    public async Task<ApiResponse<TestAttemptDto>> StartLevelTestAsync(CefrLevel level, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<TestAttemptDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!Enum.IsDefined(level))
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.InvalidRequest);
        }

        var current = await db.TestResults.AsNoTracking()
            .Where(r => r.UserId == userId && r.Kind == TestKind.Level && r.Level == level && r.CompletedAt == null)
            .OrderByDescending(r => r.StartedAt)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(ct);
        if (current is { } currentId)
        {
            return await tests.GetAsync(currentId, ct);
        }

        var status = (await StatusesAsync(userId, ct)).Single(s => s.Level == level);
        if (!status.Available)
        {
            return ApiResponse<TestAttemptDto>.Fail(TestErrorCodes.NotAvailable);
        }

        var items = await VisibleItems().Where(i => i.Level == level)
            .Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French))
            .ToListAsync(ct);
        var exercises = await db.Exercises.AsNoTracking()
            .Where(e => e.Status == ContentStatus.Validated && e.Level == level && e.Theme!.IsActive && e.Theme.Domain!.IsActive)
            .Select(TestService.ToQuestionExercise)
            .ToListAsync(ct);
        var settings = testsOptions.Value;
        var questions = builder.BuildLevelTest(items, exercises, items.Take(DistractorPool).ToList(), settings.LevelTestQuestions, settings.MaxFreeExercises, Random.Shared);

        var attempt = new TestResult
        {
            UserId = userId,
            Kind = TestKind.Level,
            Level = level,
            Questions = [.. questions],
            Answers = [.. questions.Select(_ => (string?)null)],
            StartedAt = clock.GetUtcNow(),
        };
        db.TestResults.Add(attempt);
        await db.SaveChangesAsync(ct);
        return await tests.GetAsync(attempt.Id, ct);
    }

    public async Task<IReadOnlyList<LevelTestStatusDto>> StatusesAsync(Guid userId, CancellationToken ct)
    {
        var start = await StartingLevelAsync(userId, ct);
        var items = await VisibleItems().Select(i => new { i.Id, i.ThemeId, i.Level }).ToListAsync(ct);
        var cards = await db.ReviewCards.AsNoTracking()
            .Where(c => c.UserId == userId && (c.Skill == Skill.Recognize || c.Skill == Skill.Produce))
            .Select(c => new { c.ItemId, c.Stability })
            .ToListAsync(ct);
        var stabilities = cards.ToLookup(c => c.ItemId, c => c.Stability);
        var passedThemes = (await db.TestResults.AsNoTracking()
                .Where(r => r.UserId == userId && r.Kind == TestKind.ThemeEnd && r.Passed && r.CompletedAt != null)
                .Select(r => new { r.ThemeId, r.Level })
                .ToListAsync(ct))
            .Select(r => (r.ThemeId, r.Level))
            .ToHashSet();
        var attempts = await db.TestResults.AsNoTracking()
            .Where(r => r.UserId == userId && r.Kind == TestKind.Level)
            .OrderBy(r => r.StartedAt)
            .Select(r => new { r.Id, r.Level, r.CompletedAt, r.Score, r.Passed })
            .ToListAsync(ct);
        var settings = learningOptions.Value;
        var share = testsOptions.Value.AcquiredShare;

        return Enum.GetValues<CefrLevel>().Select(level =>
        {
            var themes = items.Where(i => i.Level == level).GroupBy(i => i.ThemeId).ToList();
            var validated = themes.Count(theme =>
            {
                if (!passedThemes.Contains((theme.Key, level)))
                {
                    return false;
                }

                var acquired = theme.Count(i => CardReviews.StateOf(stabilities[i.Id].ToList(), settings) is MasteryState.Acquired or MasteryState.Mastered);
                return acquired * 100 / theme.Count() >= share;
            });
            var mine = attempts.Where(a => a.Level == level).ToList();
            var finished = mine.Where(a => a.CompletedAt is not null && a.Score is not null).ToList();
            var belowStart = level < start;

            return new LevelTestStatusDto(
                level,
                themes.Count,
                validated,
                belowStart,
                // Une fois commencé, le test reste ouvert : ses erreurs repartent en révision et feraient sinon retomber la part d'acquis.
                !belowStart && themes.Count > 0 && (validated == themes.Count || mine.Count > 0),
                finished.Count == 0 ? null : finished.Max(a => a.Score),
                finished.Any(a => a.Passed),
                mine.LastOrDefault(a => a.CompletedAt is null)?.Id);
        }).ToList();
    }

    public Task<LevelGate> GateAsync(Guid userId, CancellationToken ct) => LevelGates.GateAsync(db, userId, ct);

    public Task<IReadOnlySet<CefrLevel>> ValidatedLevelsAsync(Guid userId, CancellationToken ct) => LevelGates.ValidatedLevelsAsync(db, userId, ct);

    private Task<CefrLevel> StartingLevelAsync(Guid userId, CancellationToken ct)
        => db.Users.Where(u => u.Id == userId).Select(u => u.StartingLevel).FirstAsync(ct);

    private IQueryable<Item> VisibleItems()
        => db.Items.AsNoTracking().Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive);
}
