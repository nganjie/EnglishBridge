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

public sealed class ProgressService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IOptions<LearningOptions> options,
    TimeProvider clock) : IProgressService
{
    public async Task<ApiResponse<ThemeProgressDto>> GetThemeAsync(Guid themeId, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ThemeProgressDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!await ActiveThemeExistsAsync(themeId, ct))
        {
            return ApiResponse<ThemeProgressDto>.Fail(ContentErrorCodes.NotFound);
        }

        var items = await db.Items.AsNoTracking()
            .Where(i => i.ThemeId == themeId && i.Status == ContentStatus.Validated)
            .OrderBy(i => i.Level).ThenBy(i => i.English)
            .Select(i => i.Id)
            .ToListAsync(ct);
        var cards = await db.ReviewCards.AsNoTracking()
            .Where(c => c.UserId == userId && items.Contains(c.ItemId))
            .Select(c => new { c.ItemId, c.Stability })
            .ToListAsync(ct);
        var stabilities = cards.ToLookup(c => c.ItemId, c => c.Stability);
        var focus = await db.LearningFocus.AsNoTracking().FirstOrDefaultAsync(f => f.UserId == userId, ct);
        var isFocus = focus?.ThemeId == themeId;

        return ApiResponse<ThemeProgressDto>.Ok(new ThemeProgressDto(
            themeId,
            isFocus,
            isFocus ? focus!.Level : null,
            items.Select(id => new ItemProgressDto(id, StateOf(stabilities[id].ToList()))).ToList()));
    }

    public async Task<ApiResponse<LearningFocusDto>> SetFocusAsync(SetFocusRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<LearningFocusDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (request.Level is not { } level || !Enum.IsDefined(level))
        {
            return ApiResponse<LearningFocusDto>.Fail(StudyErrorCodes.InvalidRequest);
        }

        if (!await ActiveThemeExistsAsync(request.ThemeId, ct))
        {
            return ApiResponse<LearningFocusDto>.Fail(ContentErrorCodes.NotFound);
        }

        var focus = await db.LearningFocus.FirstOrDefaultAsync(f => f.UserId == userId, ct);
        if (focus is null)
        {
            focus = new LearningFocus { UserId = userId };
            db.LearningFocus.Add(focus);
        }

        focus.ThemeId = request.ThemeId;
        focus.Level = level;
        focus.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return ApiResponse<LearningFocusDto>.Ok(new LearningFocusDto(focus.ThemeId, focus.Level));
    }

    public async Task<ApiResponse> ClearFocusAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse.Fail(AuthErrorCodes.Unauthenticated);
        }

        await db.LearningFocus.Where(f => f.UserId == userId).ExecuteDeleteAsync(ct);
        return ApiResponse.Ok();
    }

    /// <summary>La plus faible stabilité des cartes de l'élément décide ; une carte jamais notée le laisse en apprentissage.</summary>
    private ItemProgressState StateOf(List<double?> stabilities)
    {
        if (stabilities.Count == 0)
        {
            return ItemProgressState.New;
        }

        if (stabilities.Any(s => s is null))
        {
            return ItemProgressState.Learning;
        }

        var weakest = stabilities.Min()!.Value;
        var settings = options.Value;
        return weakest >= settings.MasteredDays ? ItemProgressState.Mastered
            : weakest >= settings.AcquiredDays ? ItemProgressState.Acquired
            : ItemProgressState.Learning;
    }

    private Task<bool> ActiveThemeExistsAsync(Guid themeId, CancellationToken ct)
        => db.Themes.AnyAsync(t => t.Id == themeId && t.IsActive && t.Domain!.IsActive, ct);
}
