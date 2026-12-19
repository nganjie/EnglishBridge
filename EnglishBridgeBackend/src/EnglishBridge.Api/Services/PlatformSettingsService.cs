using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Settings;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class PlatformSettingsService(EnglishBridgeDataContext db, ICurrentUserService user, TimeProvider clock) : IPlatformSettingsService
{
    public async Task<bool> IsAiAccessEnabledAsync(CancellationToken ct)
        => await db.PlatformSettings.AsNoTracking().Select(s => (bool?)s.AiAccessEnabled).FirstOrDefaultAsync(ct) ?? true;

    public async Task<ApiResponse<PlatformSettingsDto>> GetAsync(CancellationToken ct)
    {
        var settings = await db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return ApiResponse<PlatformSettingsDto>.Ok(ToDto(settings));
    }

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

    private static PlatformSettingsDto ToDto(PlatformSettings? settings)
        => new(settings?.AiAccessEnabled ?? true, settings?.UpdatedAt);
}
