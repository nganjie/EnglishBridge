using System.Globalization;
using EnglishBridge.Models.Challenges;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Writing;

namespace EnglishBridge.Api.Services;

/// <summary>Choix des défis d'une semaine, sans rien stocker (spec defis-hebdomadaires, DH1 à DH3).</summary>
public static class WeeklyChallenges
{
    public const int RegularityDays = 5;
    private const int BaseTurns = 6;
    private const int TurnsPerLevel = 2;

    public static DateOnly WeekStart(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>Numéro continu de la semaine : fait tourner les situations et les sujets d'une semaine à l'autre.</summary>
    public static int WeekIndex(DateOnly weekStart)
    {
        var date = weekStart.ToDateTime(TimeOnly.MinValue);
        return (ISOWeek.GetYear(date) * 53) + ISOWeek.GetWeekOfYear(date);
    }

    public static int TurnsTarget(CefrLevel level) => BaseTurns + (TurnsPerLevel * (int)level);

    public static WeeklyPlan Plan(CefrLevel level, DateOnly weekStart)
    {
        var index = WeekIndex(weekStart);
        var scenarios = ConversationScenarios.For(level);
        var prompts = WritingPrompts.For(level);
        return new WeeklyPlan(level, scenarios[index % scenarios.Count], prompts[index % prompts.Count], TurnsTarget(level));
    }

    public static ChallengeDto Conversation(WeeklyPlan plan, int progress, bool available) => new(
        ChallengeKind.Conversation,
        $"Converse : {plan.Scenario.Title}",
        $"{plan.Scenario.Situation} Tiens {plan.Turns} répliques dans cette situation.",
        plan.Turns,
        Math.Min(progress, plan.Turns),
        progress >= plan.Turns,
        available,
        plan.Level,
        plan.Scenario.Id,
        null);

    public static ChallengeDto Writing(WeeklyPlan plan, int words, bool available) => new(
        ChallengeKind.Writing,
        $"Écris : {plan.Prompt.Title}",
        $"{plan.Prompt.Instructions} Au moins {plan.Prompt.MinWords} mots.",
        plan.Prompt.MinWords,
        Math.Min(words, plan.Prompt.MinWords),
        words >= plan.Prompt.MinWords,
        available,
        plan.Level,
        null,
        plan.Prompt.Id);

    public static ChallengeDto Regularity(WeeklyPlan plan, int days) => new(
        ChallengeKind.Regularity,
        $"Pratique {RegularityDays} jours",
        "Une session, une révision, un test, une rédaction ou une conversation : un peu chaque jour, cinq jours cette semaine.",
        RegularityDays,
        Math.Min(days, RegularityDays),
        days >= RegularityDays,
        true,
        plan.Level,
        null,
        null);
}

public sealed record WeeklyPlan(CefrLevel Level, ConversationScenario Scenario, WritingPromptDto Prompt, int Turns);
