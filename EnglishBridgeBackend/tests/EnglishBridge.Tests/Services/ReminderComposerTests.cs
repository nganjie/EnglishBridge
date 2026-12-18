using System.Text.Json;
using EnglishBridge.Api.Services;

namespace EnglishBridge.Tests.Services;

public sealed class ReminderComposerTests
{
    [Fact]
    public void Reminder_ListsCardsNewWordsAndStreak()
    {
        var message = ReminderComposer.Reminder(due: 12, newRemaining: 5, streak: 6)!;

        message.Title.ShouldBe("C'est l'heure de ta session");
        message.Body.ShouldBe("12 cartes à réviser et 5 mots nouveaux — garde ta série de 6 jours");
        message.Url.ShouldBe("/session");
    }

    [Fact]
    public void Reminder_UsesSingularAndSkipsEmptyParts()
    {
        ReminderComposer.Reminder(1, 0, 0)!.Body.ShouldBe("1 carte à réviser");
        ReminderComposer.Reminder(0, 1, 1)!.Body.ShouldBe("1 mot nouveau — garde ta série de 1 jour");
        ReminderComposer.Reminder(0, 0, 4).ShouldBeNull();
    }

    [Fact]
    public void Report_SummarizesTheWeek_OrNothingWhenEmpty()
    {
        var message = ReminderComposer.Report(daysStudied: 4, newlyAcquired: 23)!;

        message.Title.ShouldBe("Ton bilan de la semaine");
        message.Body.ShouldBe("4 jours d'étude, 23 mots acquis");
        message.Url.ShouldBe("/progression");
        ReminderComposer.Report(1, 0)!.Body.ShouldBe("1 jour d'étude, 0 mot acquis");
        ReminderComposer.Report(0, 3).ShouldBeNull();
    }

    [Fact]
    public void Payload_FollowsTheAngularServiceWorkerFormat()
    {
        using var json = JsonDocument.Parse(PushSender.Payload(new PushMessage("T", "B", "/session", "reminder")));
        var notification = json.RootElement.GetProperty("notification");

        notification.GetProperty("title").GetString().ShouldBe("T");
        notification.GetProperty("body").GetString().ShouldBe("B");
        var click = notification.GetProperty("data").GetProperty("onActionClick").GetProperty("default");
        click.GetProperty("operation").GetString().ShouldBe("navigateLastFocusedOrOpen");
        click.GetProperty("url").GetString().ShouldBe("/session");
    }
}
