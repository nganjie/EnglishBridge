namespace EnglishBridge.Api.Services;

/// <summary>Début de la journée de l'apprenant, dans son fuseau IANA (spec revision-fsrs, R6).</summary>
internal static class StudyDay
{
    public static DateTimeOffset Start(DateTimeOffset now, string? timeZone)
    {
        var zone = !string.IsNullOrWhiteSpace(timeZone) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var found)
            ? found
            : TimeZoneInfo.Utc;
        var midnight = TimeZoneInfo.ConvertTime(now, zone).Date;
        return new DateTimeOffset(midnight, zone.GetUtcOffset(midnight)).ToUniversalTime();
    }
}
