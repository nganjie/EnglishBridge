using System.Globalization;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Réglages, abonnements et envoi des rappels (spec rappels, N3 à N9). Le jour est marqué comme traité
/// avant l'envoi : une panne d'envoi ne produit jamais deux rappels le même jour.
/// </summary>
public sealed class ReminderService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IStudySessionService sessions,
    IDashboardService dashboards,
    IPushSender sender,
    IOptions<PushOptions> options,
    TimeProvider clock) : IReminderService
{
    private const int MaxEndpointLength = 1000;
    private const int MaxKeyLength = 200;
    private const int MaxAuthLength = 100;
    private const int MaxUserAgentLength = 300;
    private const int MinuteStep = 15;

    public async Task<ApiResponse<ReminderSettingsDto>> GetAsync(CancellationToken ct)
        => user.ActorId is { } userId
            ? ApiResponse<ReminderSettingsDto>.Ok(await DescribeAsync(userId, ct))
            : ApiResponse<ReminderSettingsDto>.Fail(AuthErrorCodes.Unauthenticated);

    public async Task<ApiResponse<ReminderSettingsDto>> UpdateAsync(UpdateReminderSettingsRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ReminderSettingsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var settings = await db.ReminderSettings.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        var time = settings?.Time ?? new TimeOnly(19, 0);
        if (request.Time is not null && !TryParseTime(request.Time, out time))
        {
            return Invalid("L'heure doit être au format HH:mm, par pas de 15 minutes.");
        }

        var days = request.Days ?? (settings is null ? Enumerable.Range(1, 7).ToList() : ReminderSchedule.Days(settings.DaysMask));
        if (days.Any(d => d is < 1 or > 7) || (request.Enabled && days.Count == 0))
        {
            return Invalid("Choisis au moins un jour, de 1 (lundi) à 7 (dimanche).");
        }

        var timeZone = request.TimeZone ?? settings?.TimeZone ?? "UTC";
        if (timeZone.Length > 64 || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
        {
            return Invalid("Fuseau horaire inconnu.");
        }

        if (settings is null)
        {
            settings = new ReminderSettings { UserId = userId };
            db.ReminderSettings.Add(settings);
        }

        settings.Enabled = request.Enabled;
        settings.Time = time;
        settings.DaysMask = ReminderSchedule.Mask(days);
        settings.TimeZone = timeZone;
        settings.WeeklyReport = request.WeeklyReport;
        settings.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return ApiResponse<ReminderSettingsDto>.Ok(await DescribeAsync(userId, ct));
    }

    public async Task<ApiResponse<ReminderSettingsDto>> SubscribeAsync(SubscribeRequest request, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ReminderSettingsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!options.Value.IsConfigured)
        {
            return ApiResponse<ReminderSettingsDto>.Fail(ReminderErrorCodes.Unavailable, "Les rappels ne sont pas activés sur ce serveur.");
        }

        var endpoint = request.Endpoint?.Trim();
        var p256dh = request.Keys?.P256dh?.Trim();
        var auth = request.Keys?.Auth?.Trim();
        if (endpoint is null || endpoint.Length > MaxEndpointLength
            || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrEmpty(p256dh) || p256dh.Length > MaxKeyLength
            || string.IsNullOrEmpty(auth) || auth.Length > MaxAuthLength)
        {
            return Invalid("Abonnement invalide.");
        }

        var subscription = await db.PushSubscriptions.FirstOrDefaultAsync(s => s.Endpoint == endpoint, ct);
        if (subscription is null)
        {
            subscription = new PushSubscription { Endpoint = endpoint, P256dh = p256dh, Auth = auth, CreatedAt = clock.GetUtcNow() };
            db.PushSubscriptions.Add(subscription);
        }

        subscription.UserId = userId;
        subscription.P256dh = p256dh;
        subscription.Auth = auth;
        subscription.UserAgent = Truncate(request.UserAgent, MaxUserAgentLength);
        await db.SaveChangesAsync(ct);
        return ApiResponse<ReminderSettingsDto>.Ok(await DescribeAsync(userId, ct));
    }

    public async Task<ApiResponse<ReminderSettingsDto>> UnsubscribeAsync(string? endpoint, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<ReminderSettingsDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return Invalid("Appareil non précisé.");
        }

        await db.PushSubscriptions.Where(s => s.UserId == userId && s.Endpoint == endpoint.Trim()).ExecuteDeleteAsync(ct);
        return ApiResponse<ReminderSettingsDto>.Ok(await DescribeAsync(userId, ct));
    }

    public async Task<ApiResponse<PushTestDto>> SendTestAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<PushTestDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!options.Value.IsConfigured)
        {
            return ApiResponse<PushTestDto>.Fail(ReminderErrorCodes.Unavailable, "Les rappels ne sont pas activés sur ce serveur.");
        }

        var subscriptions = await db.PushSubscriptions.Where(s => s.UserId == userId).ToListAsync(ct);
        if (subscriptions.Count == 0)
        {
            return ApiResponse<PushTestDto>.Fail(ReminderErrorCodes.NoDevice, "Aucun appareil n'est abonné.");
        }

        var devices = subscriptions.Count;
        var delivered = await DeliverAsync(subscriptions, ReminderComposer.Test(), ct);
        return ApiResponse<PushTestDto>.Ok(new PushTestDto(delivered, devices));
    }

    public async Task<int> SendDueAsync(CancellationToken ct)
    {
        if (!options.Value.IsConfigured)
        {
            return 0;
        }

        var now = clock.GetUtcNow();
        var candidates = await db.ReminderSettings
            .Where(s => s.Enabled || s.WeeklyReport)
            .Where(s => db.Users.Any(u => u.Id == s.UserId && !u.IsDisabled))
            .Where(s => db.PushSubscriptions.Any(p => p.UserId == s.UserId))
            .ToListAsync(ct);

        var delivered = 0;
        foreach (var settings in candidates)
        {
            var reminderDay = ReminderSchedule.ReminderDay(settings, now);
            var reportDay = ReminderSchedule.ReportDay(settings, now);
            if (reminderDay is null && reportDay is null)
            {
                continue;
            }

            settings.LastReminderOn = reminderDay ?? settings.LastReminderOn;
            settings.LastReportOn = reportDay ?? settings.LastReportOn;
            await db.SaveChangesAsync(ct);

            var messages = await ComposeAsync(settings, reminderDay is not null, reportDay is not null, ct);
            if (messages.Count == 0)
            {
                continue;
            }

            var subscriptions = await db.PushSubscriptions.Where(s => s.UserId == settings.UserId).ToListAsync(ct);
            foreach (var message in messages)
            {
                delivered += await DeliverAsync(subscriptions, message, ct);
            }
        }

        return delivered;
    }

    private async Task<List<PushMessage>> ComposeAsync(ReminderSettings settings, bool reminder, bool report, CancellationToken ct)
    {
        var messages = new List<PushMessage>();
        var dashboard = await dashboards.ForUserAsync(settings.UserId, settings.TimeZone, ct);
        if (report && ReminderComposer.Report(dashboard.Week.DaysStudied, dashboard.Week.NewlyAcquired) is { } summary)
        {
            messages.Add(summary);
        }

        if (reminder && !dashboard.StudiedToday)
        {
            var counts = (await sessions.ForUserAsync(settings.UserId, settings.TimeZone, ct)).Counts;
            if (ReminderComposer.Reminder(counts.Due, counts.NewRemaining, dashboard.CurrentStreak) is { } daily)
            {
                messages.Add(daily);
            }
        }

        return messages;
    }

    /// <summary>Envoie à chaque appareil ; supprime les abonnements expirés (N5).</summary>
    private async Task<int> DeliverAsync(List<PushSubscription> subscriptions, PushMessage message, CancellationToken ct)
    {
        var delivered = 0;
        foreach (var subscription in subscriptions.ToList())
        {
            switch (await sender.SendAsync(subscription, message, ct))
            {
                case PushDelivery.Delivered:
                    subscription.LastSuccessAt = clock.GetUtcNow();
                    delivered++;
                    break;
                case PushDelivery.Gone:
                    db.PushSubscriptions.Remove(subscription);
                    subscriptions.Remove(subscription);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
        return delivered;
    }

    private async Task<ReminderSettingsDto> DescribeAsync(Guid userId, CancellationToken ct)
    {
        var settings = await db.ReminderSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct)
            ?? new ReminderSettings { UserId = userId, TimeZone = "UTC" };
        var devices = await db.PushSubscriptions.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new PushDeviceDto(s.Id, s.Endpoint, s.UserAgent, s.CreatedAt))
            .ToListAsync(ct);
        var push = options.Value;
        return new ReminderSettingsDto(
            push.IsConfigured,
            push.IsConfigured ? push.PublicKey : null,
            settings.Enabled,
            settings.Time.ToString("HH:mm", CultureInfo.InvariantCulture),
            ReminderSchedule.Days(settings.DaysMask),
            settings.TimeZone,
            settings.WeeklyReport,
            devices);
    }

    private static bool TryParseTime(string value, out TimeOnly time)
        => TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time)
            && time.Minute % MinuteStep == 0;

    private static string? Truncate(string? value, int max)
        => string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value.Trim() : value.Trim()[..max];

    private static ApiResponse<ReminderSettingsDto> Invalid(string error)
        => ApiResponse<ReminderSettingsDto>.Fail(ReminderErrorCodes.InvalidRequest, error);
}
