using EnglishBridge.Api.Services;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Services;

public sealed class WeeklyChallengesTests
{
    [Fact]
    public void WeekStart_IsTheMonday()
    {
        WeeklyChallenges.WeekStart(new DateOnly(2026, 12, 19)).ShouldBe(new DateOnly(2026, 12, 14));
        WeeklyChallenges.WeekStart(new DateOnly(2026, 12, 14)).ShouldBe(new DateOnly(2026, 12, 14));
        WeeklyChallenges.WeekStart(new DateOnly(2026, 12, 20)).ShouldBe(new DateOnly(2026, 12, 14));
    }

    [Fact]
    public void Plan_StaysAtTheLevel_AndChangesFromOneWeekToTheNext()
    {
        var week = new DateOnly(2026, 12, 14);

        var plan = WeeklyChallenges.Plan(CefrLevel.B1, week);
        var next = WeeklyChallenges.Plan(CefrLevel.B1, week.AddDays(7));

        plan.Scenario.Level.ShouldBe(CefrLevel.B1);
        plan.Prompt.Level.ShouldBe(CefrLevel.B1);
        plan.Turns.ShouldBe(10);
        next.Scenario.Id.ShouldNotBe(plan.Scenario.Id);
        next.Prompt.Id.ShouldNotBe(plan.Prompt.Id);
        WeeklyChallenges.Plan(CefrLevel.B1, week).ShouldBe(plan);
        WeeklyChallenges.TurnsTarget(CefrLevel.A1).ShouldBe(6);
        WeeklyChallenges.TurnsTarget(CefrLevel.C2).ShouldBe(16);
    }

    [Fact]
    public void Challenges_CapTheProgress_AndCompleteAtTheTarget()
    {
        var plan = WeeklyChallenges.Plan(CefrLevel.A1, new DateOnly(2026, 12, 14));

        var oral = WeeklyChallenges.Conversation(plan, 9, available: true);
        oral.Progress.ShouldBe(6);
        oral.Completed.ShouldBeTrue();
        oral.ScenarioId.ShouldBe(plan.Scenario.Id);
        WeeklyChallenges.Writing(plan, plan.Prompt.MinWords - 1, available: false).Completed.ShouldBeFalse();
        WeeklyChallenges.Regularity(plan, 2).Progress.ShouldBe(2);
    }
}
