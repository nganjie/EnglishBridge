using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Moment des rappels (spec rappels, N4, N6, N8) : l'heure choisie, à l'heure locale de l'apprenant,
/// avec une fenêtre de rattrapage si l'API était arrêtée à l'heure dite. Un rappel et un bilan au plus par jour.
/// </summary>
public static class ReminderSchedule
{
    /// <summary>Retard toléré après l'heure choisie ; au-delà, le rappel du jour est perdu.</summary>
    public static readonly TimeSpan CatchUp = TimeSpan.FromHours(2);

    /// <summary>Masque des jours depuis la numérotation de l'interface : 1 = lundi … 7 = dimanche.</summary>
    public static int Mask(IEnumerable<int> days)
        => days.Aggregate(0, (mask, day) => mask | (1 << (day % 7)));

    /// <summary>Jours du masque, dans la numérotation de l'interface (1 = lundi … 7 = dimanche).</summary>
    public static IReadOnlyList<int> Days(int mask)
        => Enumerable.Range(1, 7).Where(day => (mask & (1 << (day % 7))) != 0).ToList();

    /// <summary>
    /// Journée locale dont l'heure de rappel est passée depuis moins de <see cref="CatchUp"/>, ou rien.
    /// Le calcul se fait sur l'heure murale : un changement d'heure ne lève pas d'erreur.
    /// </summary>
    public static DateOnly? DueDay(DateTimeOffset now, TimeZoneInfo zone, TimeOnly time)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var today = DateOnly.FromDateTime(local);
        foreach (var day in new[] { today, today.AddDays(-1) })
        {
            var elapsed = local - day.ToDateTime(time);
            if (elapsed >= TimeSpan.Zero && elapsed < CatchUp)
            {
                return day;
            }
        }

        return null;
    }

    /// <summary>Jour du rappel quotidien à traiter maintenant, ou rien.</summary>
    public static DateOnly? ReminderDay(ReminderSettings settings, DateTimeOffset now)
    {
        if (!settings.Enabled || DueDay(now, DashboardCalculator.Zone(settings.TimeZone), settings.Time) is not { } day)
        {
            return null;
        }

        return (settings.DaysMask & (1 << (int)day.DayOfWeek)) != 0 && settings.LastReminderOn != day ? day : null;
    }

    /// <summary>Jour du bilan de la semaine à traiter maintenant (un lundi), ou rien.</summary>
    public static DateOnly? ReportDay(ReminderSettings settings, DateTimeOffset now)
    {
        if (!settings.WeeklyReport || DueDay(now, DashboardCalculator.Zone(settings.TimeZone), settings.Time) is not { } day)
        {
            return null;
        }

        return day.DayOfWeek == DayOfWeek.Monday && settings.LastReportOn != day ? day : null;
    }
}
