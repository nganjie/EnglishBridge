using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Api.Services;

/// <summary>Calculs purs du tableau de bord (spec tableau-de-bord) : jours, série, temps, acquisitions, niveau.</summary>
public static class DashboardCalculator
{
    /// <summary>Durée comptée au plus pour une réponse à une carte (T5).</summary>
    public const int MaxAnswerMs = 60_000;

    /// <summary>Durée comptée au plus pour un passage de test ou de mini-quiz (T5).</summary>
    public static readonly TimeSpan MaxAttempt = TimeSpan.FromMinutes(30);

    public static TimeZoneInfo Zone(string? timeZone)
        => !string.IsNullOrWhiteSpace(timeZone) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var found)
            ? found
            : TimeZoneInfo.Utc;

    public static DateOnly LocalDay(DateTimeOffset instant, TimeZoneInfo zone)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    public static int Percent(int part, int total) => total == 0 ? 0 : part * 100 / total;

    /// <summary>
    /// Série en cours et record (T4). La série court jusqu'à aujourd'hui, ou jusqu'à hier tant qu'aujourd'hui
    /// n'est pas fait : elle ne tombe à 0 que le lendemain d'un jour manqué.
    /// </summary>
    public static (int Current, int Record) Streaks(IEnumerable<DateOnly> days, DateOnly today)
    {
        var set = days.ToHashSet();
        var record = 0;
        foreach (var day in set.Where(d => !set.Contains(d.AddDays(-1))))
        {
            var length = 1;
            while (set.Contains(day.AddDays(length)))
            {
                length++;
            }

            record = Math.Max(record, length);
        }

        var cursor = set.Contains(today) ? today : today.AddDays(-1);
        var current = 0;
        while (set.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }

        return (current, record);
    }

    /// <summary>Temps d'étude en secondes : réponses plafonnées à 60 s, passages plafonnés à 30 min (T5).</summary>
    public static int StudySeconds(IEnumerable<int?> answerDurationsMs, IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> attempts)
    {
        var answers = answerDurationsMs.Sum(ms => ms is > 0 ? Math.Min(ms.Value, MaxAnswerMs) : 0L);
        var tests = attempts.Sum(a =>
        {
            var length = a.End - a.Start;
            return length <= TimeSpan.Zero ? 0L : (long)Math.Min(length.TotalMilliseconds, MaxAttempt.TotalMilliseconds);
        });
        return (int)((answers + tests) / 1000);
    }

    /// <summary>
    /// Pour chaque élément acquis à la fin de l'historique, le moment où la plus faible stabilité de ses cartes
    /// (celles déjà répondues) a franchi le seuil pour la dernière fois.
    /// </summary>
    public static IReadOnlyDictionary<Guid, DateTimeOffset> AcquiredAt(IEnumerable<CardAnswer> answers, double acquiredDays)
    {
        var stabilities = new Dictionary<Guid, Dictionary<Guid, double>>();
        var acquired = new Dictionary<Guid, DateTimeOffset>();
        foreach (var answer in answers.OrderBy(a => a.At))
        {
            if (!stabilities.TryGetValue(answer.ItemId, out var cards))
            {
                cards = [];
                stabilities[answer.ItemId] = cards;
            }

            var wasAcquired = cards.Count > 0 && cards.Values.Min() >= acquiredDays;
            cards[answer.CardId] = answer.StabilityAfter;
            var isAcquired = cards.Values.Min() >= acquiredDays;
            if (isAcquired && !wasAcquired)
            {
                acquired[answer.ItemId] = answer.At;
            }
            else if (!isAcquired)
            {
                acquired.Remove(answer.ItemId);
            }
        }

        return acquired;
    }

    /// <summary>
    /// Niveau actuel et place de chaque niveau (T7). On parcourt A1 → C2 : un niveau sous le niveau de départ
    /// est acquis d'office, un niveau sans contenu est sauté, les autres passent avec assez d'éléments acquis
    /// ou un test de niveau réussi (<paramref name="validatedLevels"/>, spec tests-positionnement-niveau, P8).
    /// </summary>
    public static LevelStanding Standing(
        IReadOnlyCollection<LevelCount> counts,
        CefrLevel startingLevel,
        int acquiredShare,
        IReadOnlySet<CefrLevel>? validatedLevels = null)
    {
        var byLevel = counts.ToDictionary(c => c.Level);
        var levels = Enum.GetValues<CefrLevel>()
            .Select(level => byLevel.TryGetValue(level, out var count) ? count : new LevelCount(level, 0, 0, 0))
            .Select(c =>
            {
                var percent = Percent(c.AcquiredCount, c.ItemCount);
                var status = c.ItemCount > 0 && (percent >= acquiredShare || validatedLevels?.Contains(c.Level) == true) ? LevelStatus.Acquired
                    : c.SeenCount > 0 ? LevelStatus.InProgress
                    : LevelStatus.Upcoming;
                return new LevelProgressDto(c.Level, c.ItemCount, c.AcquiredCount, percent, status);
            })
            .ToList();

        var current = startingLevel;
        foreach (var level in levels)
        {
            if (level.Level < startingLevel || level.ItemCount == 0)
            {
                continue;
            }

            if (level.Status != LevelStatus.Acquired)
            {
                break;
            }

            current = level.Level > current ? level.Level : current;
        }

        var next = levels.FirstOrDefault(l => l.Level > current && l.ItemCount > 0);
        return new LevelStanding(current, next?.Level, next?.Percent ?? 0, levels);
    }
}
