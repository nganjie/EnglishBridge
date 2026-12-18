using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Positionnement par paliers : un palier est un passage de type <see cref="TestKind.Placement"/> à un niveau.
/// Les paliers d'une série montent toujours ; un palier qui ne monte pas commence une nouvelle série.
/// </summary>
public sealed class PlacementService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IQuestionBuilder builder,
    IOptions<TestsOptions> testsOptions,
    TimeProvider clock) : IPlacementService
{
    public async Task<ApiResponse<PlacementDto>> GetAsync(CancellationToken ct)
        => user.ActorId is { } userId
            ? ApiResponse<PlacementDto>.Ok(await StateAsync(userId, ct))
            : ApiResponse<PlacementDto>.Fail(AuthErrorCodes.Unauthenticated);

    public async Task<ApiResponse<PlacementDto>> StartAsync(StartPlacementRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PlacementDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var levels = await PlacementLevelsAsync(ct);
        if (levels.Count == 0)
        {
            return ApiResponse<PlacementDto>.Fail(TestErrorCodes.NotAvailable);
        }

        var run = await RunAsync(userId, ct);
        var state = Describe(run, levels);
        if (state.Status == PlacementStatus.InProgress && state.AttemptId is not null && !request.Restart)
        {
            return ApiResponse<PlacementDto>.Ok(state);
        }

        CefrLevel next;
        if (state.Status == PlacementStatus.InProgress && !request.Restart)
        {
            next = levels.First(l => l > run[^1].Level!.Value);
        }
        else
        {
            // Nouvelle série : le palier en cours éventuel est abandonné (terminé sans note).
            var now = clock.GetUtcNow();
            foreach (var open in await db.TestResults.Where(r => r.UserId == userId && r.Kind == TestKind.Placement && r.CompletedAt == null).ToListAsync(ct))
            {
                open.CompletedAt = now;
            }

            next = levels[0];
        }

        db.TestResults.Add(await NewStepAsync(userId, next, ct));
        await db.SaveChangesAsync(ct);
        return ApiResponse<PlacementDto>.Ok(await StateAsync(userId, ct));
    }

    public async Task<PlacementDto> StateAsync(Guid userId, CancellationToken ct)
        => Describe(await RunAsync(userId, ct), await PlacementLevelsAsync(ct));

    public async Task SettleAsync(Guid userId, CancellationToken ct)
    {
        var state = await StateAsync(userId, ct);
        if (state is not { Status: PlacementStatus.Done, Result: { } result })
        {
            return;
        }

        var account = await db.Users.FirstAsync(u => u.Id == userId, ct);
        if (account.StartingLevel != result)
        {
            account.StartingLevel = result;
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// État d'une série : vide → jamais commencé ; dernier palier ouvert → en cours ; dernier palier réussi
    /// avec un niveau au-dessus → en cours (palier suivant à commencer) ; sinon terminé (P4).
    /// </summary>
    internal static PlacementDto Describe(IReadOnlyList<TestResult> run, IReadOnlyList<CefrLevel> levels)
    {
        var steps = run.Select(r => new PlacementStepDto(r.Id, r.Level!.Value, r.Score, r.Passed, r.CompletedAt is not null)).ToList();
        var available = levels.Count > 0;
        if (run.Count == 0)
        {
            return new PlacementDto(available, PlacementStatus.None, null, steps, null);
        }

        var last = run[^1];
        if (last.CompletedAt is null)
        {
            return new PlacementDto(available, PlacementStatus.InProgress, last.Id, steps, null);
        }

        var level = last.Level!.Value;
        if (!last.Passed)
        {
            return new PlacementDto(available, PlacementStatus.Done, null, steps, level);
        }

        if (levels.Any(l => l > level))
        {
            return new PlacementDto(available, PlacementStatus.InProgress, null, steps, null);
        }

        var result = level == CefrLevel.C2 ? CefrLevel.C2 : level + 1;
        return new PlacementDto(available, PlacementStatus.Done, null, steps, result);
    }

    /// <summary>Dernière série : les paliers qui suivent le dernier palier qui ne montait pas.</summary>
    private async Task<List<TestResult>> RunAsync(Guid userId, CancellationToken ct)
    {
        var all = await db.TestResults.AsNoTracking()
            .Where(r => r.UserId == userId && r.Kind == TestKind.Placement && r.Level != null)
            .OrderBy(r => r.StartedAt).ThenBy(r => r.Id)
            .ToListAsync(ct);
        var start = 0;
        for (var i = 1; i < all.Count; i++)
        {
            if (all[i].Level <= all[i - 1].Level)
            {
                start = i;
            }
        }

        return all.Skip(start).ToList();
    }

    /// <summary>Niveaux qui ont assez d'éléments validés pour faire un palier, du plus bas au plus haut.</summary>
    private async Task<List<CefrLevel>> PlacementLevelsAsync(CancellationToken ct)
    {
        var min = testsOptions.Value.PlacementMinItems;
        return (await VisibleItems().GroupBy(i => i.Level).Where(g => g.Count() >= min).Select(g => g.Key).ToListAsync(ct))
            .Order()
            .ToList();
    }

    private async Task<TestResult> NewStepAsync(Guid userId, CefrLevel level, CancellationToken ct)
    {
        var items = await VisibleItems().Where(i => i.Level == level)
            .OrderBy(i => i.Id)
            .Select(i => new QuestionItem(i.Id, i.ThemeId, i.Level, i.English, i.French))
            .ToListAsync(ct);
        var exercises = await db.Exercises.AsNoTracking()
            .Where(e => e.Status == ContentStatus.Validated && e.Level == level && e.Theme!.IsActive && e.Theme.Domain!.IsActive)
            .Select(TestService.ToQuestionExercise)
            .ToListAsync(ct);
        var questions = builder.BuildLevelTest(items, exercises, items, testsOptions.Value.PlacementQuestions, 0, Random.Shared);

        return new TestResult
        {
            UserId = userId,
            Kind = TestKind.Placement,
            Level = level,
            Questions = [.. questions],
            Answers = [.. questions.Select(_ => (string?)null)],
            StartedAt = clock.GetUtcNow(),
        };
    }

    private IQueryable<Item> VisibleItems()
        => db.Items.AsNoTracking().Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive);
}
