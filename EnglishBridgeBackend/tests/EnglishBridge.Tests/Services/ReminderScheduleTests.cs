using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;

namespace EnglishBridge.Tests.Services;

public sealed class ReminderScheduleTests
{
    private static readonly TimeZoneInfo Paris = DashboardCalculator.Zone("Europe/Paris");

    [Fact]
    public void Mask_RoundTripsDaysNumberedFromMonday()
    {
        var mask = ReminderSchedule.Mask([1, 3, 7]);

        mask.ShouldBe((1 << (int)DayOfWeek.Monday) | (1 << (int)DayOfWeek.Wednesday) | (1 << (int)DayOfWeek.Sunday));
        ReminderSchedule.Days(mask).ShouldBe([1, 3, 7]);
        ReminderSchedule.Days(0b111_1111).ShouldBe([1, 2, 3, 4, 5, 6, 7]);
    }

    [Theory]
    [InlineData(17, 59, null)]
    [InlineData(18, 0, 18)]
    [InlineData(19, 59, 18)]
    [InlineData(20, 0, null)]
    public void DueDay_OpensAtTheChosenLocalTime_ForTwoHours(int hourUtc, int minuteUtc, int? expectedDay)
    {
        // 19:00 à Paris (UTC+1 en décembre) = 18:00 UTC.
        var now = new DateTimeOffset(2026, 12, 18, hourUtc, minuteUtc, 0, TimeSpan.Zero);

        var day = ReminderSchedule.DueDay(now, Paris, new TimeOnly(19, 0));

        day.ShouldBe(expectedDay is { } d ? new DateOnly(2026, 12, d) : null);
    }

    [Fact]
    public void DueDay_LateTime_CatchesUpAfterMidnight_ForThePreviousDay()
    {
        var now = new DateTimeOffset(2026, 12, 18, 23, 30, 0, TimeSpan.Zero); // 00:30 le 19 à Paris

        ReminderSchedule.DueDay(now, Paris, new TimeOnly(23, 45)).ShouldBe(new DateOnly(2026, 12, 18));
    }

    [Fact]
    public void ReminderDay_RespectsEnabledDaysAndOncePerDay()
    {
        var friday = new DateTimeOffset(2026, 12, 18, 18, 5, 0, TimeSpan.Zero); // vendredi 19:05 à Paris
        var settings = new ReminderSettings { Enabled = true, TimeZone = "Europe/Paris", Time = new TimeOnly(19, 0) };

        ReminderSchedule.ReminderDay(settings, friday).ShouldBe(new DateOnly(2026, 12, 18));

        settings.LastReminderOn = new DateOnly(2026, 12, 18);
        ReminderSchedule.ReminderDay(settings, friday).ShouldBeNull();

        settings.LastReminderOn = null;
        settings.DaysMask = ReminderSchedule.Mask([1, 2, 3, 4]);
        ReminderSchedule.ReminderDay(settings, friday).ShouldBeNull();

        settings.DaysMask = 0b111_1111;
        settings.Enabled = false;
        ReminderSchedule.ReminderDay(settings, friday).ShouldBeNull();
    }

    [Fact]
    public void ReportDay_OnlyOnMonday_WhenTheReportIsOn()
    {
        var monday = new DateTimeOffset(2026, 12, 21, 18, 10, 0, TimeSpan.Zero);
        var settings = new ReminderSettings { WeeklyReport = true, TimeZone = "Europe/Paris", Time = new TimeOnly(19, 0) };

        ReminderSchedule.ReportDay(settings, monday).ShouldBe(new DateOnly(2026, 12, 21));
        ReminderSchedule.ReportDay(settings, monday.AddDays(1)).ShouldBeNull();

        settings.LastReportOn = new DateOnly(2026, 12, 21);
        ReminderSchedule.ReportDay(settings, monday).ShouldBeNull();
    }
}
