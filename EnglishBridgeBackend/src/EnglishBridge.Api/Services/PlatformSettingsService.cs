using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed class PlatformSettingsService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    TimeProvider clock,
    IOptions<LearningOptions> learningOptions,
    IOptions<ClaudeOptions> claudeOptions) : IPlatformSettingsService
{
    public const int MaxNewItemsPerDay = 50;
    public const int MinReviewsPerDay = 10;
    public const int MaxReviewsPerDay = 1000;
    public const int MaxDailyCorrections = 100;
    public const int MaxDailyConversationMessages = 500;

    public async Task<bool> IsAiAccessEnabledAsync(CancellationToken ct)
        => await db.PlatformSettings.AsNoTracking().Select(s => (bool?)s.AiAccessEnabled).FirstOrDefaultAsync(ct) ?? true;

    public async Task<ApiResponse<PlatformSettingsDto>> GetAsync(CancellationToken ct)
        => ApiResponse<PlatformSettingsDto>.Ok(ToDto(await db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync(ct)));

    public async Task<PlatformLimits> GetLimitsAsync(CancellationToken ct)
        => Merge(await db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync(ct));

    public async Task<ApiResponse<PublicSettingsDto>> GetPublicAsync(CancellationToken ct)
        => ApiResponse<PublicSettingsDto>.Ok(new PublicSettingsDto((await GetLimitsAsync(ct)).DefaultAccent));

    public async Task<ApiResponse<PlatformSettingsDto>> SetAiAccessAsync(SetAiAccessRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Enabled is not { } enabled)
        {
            return ApiResponse<PlatformSettingsDto>.Fail(SettingsErrorCodes.InvalidRequest);
        }

        var settings = await LoadForUpdateAsync(ct);
        settings.AiAccessEnabled = enabled;
        Touch(settings);
        await db.SaveChangesAsync(ct);
        return ApiResponse<PlatformSettingsDto>.Ok(ToDto(settings));
    }

    public async Task<ApiResponse<PlatformSettingsDto>> SaveLimitsAsync(SaveLimitsRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = new RequestValidation();
        Range(validation, "new_items_per_day", request.NewItemsPerDay, 1, MaxNewItemsPerDay);
        Range(validation, "max_reviews_per_day", request.MaxReviewsPerDay, MinReviewsPerDay, MaxReviewsPerDay);
        Range(validation, "daily_corrections", request.DailyCorrections, 0, MaxDailyCorrections);
        Range(validation, "daily_conversation_messages", request.DailyConversationMessages, 0, MaxDailyConversationMessages);
        if (request.DefaultAccent is null)
        {
            validation.Add("default_accent", FieldErrorCodes.Required);
        }
        else if (!Accents.IsKnown(request.DefaultAccent))
        {
            validation.Add("default_accent", FieldErrorCodes.Invalid);
        }

        if (!validation.IsValid)
        {
            return validation.ToFailure<PlatformSettingsDto>();
        }

        var defaults = Defaults();
        var settings = await LoadForUpdateAsync(ct);
        settings.NewItemsPerDay = Override(request.NewItemsPerDay!.Value, defaults.NewItemsPerDay);
        settings.MaxReviewsPerDay = Override(request.MaxReviewsPerDay!.Value, defaults.MaxReviewsPerDay);
        settings.DailyCorrections = Override(request.DailyCorrections!.Value, defaults.DailyCorrections);
        settings.DailyConversationMessages = Override(request.DailyConversationMessages!.Value, defaults.DailyConversationMessages);
        settings.DefaultAccent = request.DefaultAccent == defaults.DefaultAccent ? null : request.DefaultAccent;
        Touch(settings);
        await db.SaveChangesAsync(ct);
        return ApiResponse<PlatformSettingsDto>.Ok(ToDto(settings));
    }

    private static void Range(RequestValidation validation, string field, int? value, int min, int max)
    {
        if (value is null)
        {
            validation.Add(field, FieldErrorCodes.Required);
        }
        else if (value < min || value > max)
        {
            validation.Add(field, FieldErrorCodes.Invalid);
        }
    }

    private static int? Override(int value, int fallback) => value == fallback ? null : value;

    private PlatformLimits Defaults()
    {
        var learning = learningOptions.Value;
        var claude = claudeOptions.Value;
        return new PlatformLimits(
            learning.NewItemsPerDay,
            learning.MaxReviewsPerDay,
            Accents.IsKnown(learning.DefaultAccent) ? learning.DefaultAccent : Accents.British,
            claude.DailyCorrections,
            claude.DailyConversationMessages);
    }

    private PlatformLimits Merge(PlatformSettings? settings)
    {
        var defaults = Defaults();
        return settings is null
            ? defaults
            : new PlatformLimits(
                settings.NewItemsPerDay ?? defaults.NewItemsPerDay,
                settings.MaxReviewsPerDay ?? defaults.MaxReviewsPerDay,
                settings.DefaultAccent ?? defaults.DefaultAccent,
                settings.DailyCorrections ?? defaults.DailyCorrections,
                settings.DailyConversationMessages ?? defaults.DailyConversationMessages);
    }

    private async Task<PlatformSettings> LoadForUpdateAsync(CancellationToken ct)
    {
        var settings = await db.PlatformSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new PlatformSettings();
            db.PlatformSettings.Add(settings);
        }

        return settings;
    }

    private void Touch(PlatformSettings settings)
    {
        settings.UpdatedAt = clock.GetUtcNow();
        settings.UpdatedBy = user.ActorId;
    }

    private PlatformSettingsDto ToDto(PlatformSettings? settings)
        => new(settings?.AiAccessEnabled ?? true, settings?.UpdatedAt, Merge(settings), Defaults());
}
