using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;

namespace EnglishBridge.Tests.Services;

public sealed class DashboardCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);

    [Fact]
    public void LocalDay_UsesTheLearnerTimeZone_AndUtcWhenUnknown()
    {
        var instant = new DateTimeOffset(2026, 12, 18, 23, 30, 0, TimeSpan.Zero);

        DashboardCalculator.LocalDay(instant, DashboardCalculator.Zone("Europe/Paris")).ShouldBe(new DateOnly(2026, 12, 19));
        DashboardCalculator.LocalDay(instant, DashboardCalculator.Zone("America/New_York")).ShouldBe(new DateOnly(2026, 12, 18));
        DashboardCalculator.LocalDay(instant, DashboardCalculator.Zone("Mars/Olympus")).ShouldBe(new DateOnly(2026, 12, 18));
        DashboardCalculator.LocalDay(instant, DashboardCalculator.Zone(null)).ShouldBe(new DateOnly(2026, 12, 18));
    }

    [Fact]
    public void Streaks_CountUpToToday_OrYesterdayWhenTodayIsNotDoneYet()
    {
        DashboardCalculator.Streaks([Today, Today.AddDays(-1), Today.AddDays(-2)], Today).ShouldBe((3, 3));
        DashboardCalculator.Streaks([Today.AddDays(-1), Today.AddDays(-2)], Today).ShouldBe((2, 2));
        DashboardCalculator.Streaks([Today.AddDays(-2), Today.AddDays(-3)], Today).ShouldBe((0, 2));
        DashboardCalculator.Streaks([], Today).ShouldBe((0, 0));
    }

    [Fact]
    public void Streaks_RecordIsTheLongestRunOverTheWholeHistory_IgnoringDuplicates()
    {
        var days = new[]
        {
            Today, Today, Today.AddDays(-1),
            Today.AddDays(-10), Today.AddDays(-11), Today.AddDays(-12), Today.AddDays(-13),
            Today.AddDays(-20),
        };

        DashboardCalculator.Streaks(days, Today).ShouldBe((2, 4));
    }

    [Fact]
    public void StudySeconds_CapsEachAnswerAndEachAttempt()
    {
        var start = new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

        DashboardCalculator.StudySeconds(
            [5_000, 120_000, null, 0],
            [(start, start.AddMinutes(10)), (start, start.AddHours(2)), (start, start.AddMinutes(-1))])
            .ShouldBe(5 + 60 + (10 * 60) + (30 * 60));
    }

    [Fact]
    public void AcquiredAt_IsWhenTheWeakestCardOfTheItemReachesTheThreshold()
    {
        var item = Guid.NewGuid();
        var recognize = Guid.NewGuid();
        var produce = Guid.NewGuid();
        var t0 = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        var result = DashboardCalculator.AcquiredAt(
            [
                new CardAnswer(recognize, item, t0, 8),
                new CardAnswer(produce, item, t0.AddDays(1), 3),
                new CardAnswer(produce, item, t0.AddDays(5), 9),
            ],
            7);

        result[item].ShouldBe(t0.AddDays(5));
    }

    [Fact]
    public void AcquiredAt_KeepsTheLastCrossing_AndLeavesOutItemsBelowTheThreshold()
    {
        var item = Guid.NewGuid();
        var never = Guid.NewGuid();
        var card = Guid.NewGuid();
        var t0 = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        var result = DashboardCalculator.AcquiredAt(
            [
                new CardAnswer(card, item, t0, 10),
                new CardAnswer(card, item, t0.AddDays(10), 2),
                new CardAnswer(card, item, t0.AddDays(12), 12),
                new CardAnswer(Guid.NewGuid(), never, t0, 3),
            ],
            7);

        result[item].ShouldBe(t0.AddDays(12));
        result.ContainsKey(never).ShouldBeFalse();
    }

    [Fact]
    public void Standing_CurrentLevelIsTheHighestConsecutiveAcquiredLevel()
    {
        var standing = DashboardCalculator.Standing(
            [
                new LevelCount(CefrLevel.A1, 10, 9, 10),
                new LevelCount(CefrLevel.A2, 10, 8, 10),
                new LevelCount(CefrLevel.B1, 20, 5, 8),
                new LevelCount(CefrLevel.B2, 10, 9, 10),
            ],
            CefrLevel.A1,
            80);

        standing.CurrentLevel.ShouldBe(CefrLevel.A2);
        standing.NextLevel.ShouldBe(CefrLevel.B1);
        standing.NextLevelPercent.ShouldBe(25);
        standing.Levels.Select(l => l.Status).ShouldBe(
        [
            LevelStatus.Acquired, LevelStatus.Acquired, LevelStatus.InProgress,
            LevelStatus.Acquired, LevelStatus.Upcoming, LevelStatus.Upcoming,
        ]);
        standing.Levels.Count.ShouldBe(6);
    }

    [Fact]
    public void Standing_NeverGoesBelowTheStartingLevel_AndSkipsLevelsWithoutContent()
    {
        var nothing = DashboardCalculator.Standing([new LevelCount(CefrLevel.A1, 10, 0, 0)], CefrLevel.B1, 80);
        nothing.CurrentLevel.ShouldBe(CefrLevel.B1);
        nothing.NextLevel.ShouldBeNull();
        nothing.NextLevelPercent.ShouldBe(0);

        var skipped = DashboardCalculator.Standing(
            [new LevelCount(CefrLevel.A1, 5, 5, 5), new LevelCount(CefrLevel.B1, 4, 1, 1)],
            CefrLevel.A1,
            80);
        skipped.CurrentLevel.ShouldBe(CefrLevel.A1);
        skipped.NextLevel.ShouldBe(CefrLevel.B1);
        skipped.Levels.Single(l => l.Level == CefrLevel.A2).Status.ShouldBe(LevelStatus.Upcoming);

        var started = DashboardCalculator.Standing(
            [new LevelCount(CefrLevel.A1, 5, 0, 0), new LevelCount(CefrLevel.A2, 5, 4, 5)],
            CefrLevel.A2,
            80);
        started.CurrentLevel.ShouldBe(CefrLevel.A2);
    }

    [Fact]
    public void Standing_CountsALevelValidatedByItsTest_AsAcquired()
    {
        var standing = DashboardCalculator.Standing(
            [new LevelCount(CefrLevel.A1, 10, 5, 10), new LevelCount(CefrLevel.A2, 10, 0, 1)],
            CefrLevel.A1,
            80,
            new HashSet<CefrLevel> { CefrLevel.A1 });

        standing.Levels[0].Status.ShouldBe(LevelStatus.Acquired);
        standing.CurrentLevel.ShouldBe(CefrLevel.A1);
        standing.NextLevel.ShouldBe(CefrLevel.A2);
    }

    [Fact]
    public void Standing_WithNothingAcquired_StaysOnTheStartingLevel()
    {
        var standing = DashboardCalculator.Standing([new LevelCount(CefrLevel.A1, 10, 0, 2)], CefrLevel.A1, 80);

        standing.CurrentLevel.ShouldBe(CefrLevel.A1);
        standing.NextLevel.ShouldBeNull();
        standing.Levels[0].ShouldBe(new LevelProgressDto(CefrLevel.A1, 10, 0, 0, LevelStatus.InProgress));
    }

    [Fact]
    public void Percent_RoundsDown_AndIsZeroWithoutTotal()
    {
        DashboardCalculator.Percent(2, 3).ShouldBe(66);
        DashboardCalculator.Percent(0, 0).ShouldBe(0);
    }
}
