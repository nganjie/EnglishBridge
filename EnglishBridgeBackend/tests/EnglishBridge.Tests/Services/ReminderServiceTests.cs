using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class ReminderServiceTests(TestDatabaseFixture database)
{
    // Lundi 21 décembre 2026, 19:05 à Paris.
    private static readonly DateTimeOffset Monday = new(2026, 12, 21, 18, 5, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Monday);
    private readonly FakePushSender sender = new();
    private readonly FakeLearning learning = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static PushOptions Configured => new() { PublicKey = "public-key", PrivateKey = "private-key", Subject = "mailto:test@example.com" };

    [Fact]
    public async Task Get_WithoutSettings_ReturnsDefaults()
    {
        var user = await LearnerAsync();

        var settings = (await Service(user).GetAsync(Ct)).Data!;

        settings.ShouldBe(settings with { Available = true, PublicKey = "public-key", Enabled = false, Time = "19:00", TimeZone = "UTC", WeeklyReport = false });
        settings.Days.ShouldBe([1, 2, 3, 4, 5, 6, 7]);
        settings.Devices.ShouldBeEmpty();
        (await Service(user, new PushOptions()).GetAsync(Ct)).Data!.Available.ShouldBeFalse();
    }

    [Fact]
    public async Task Update_SavesTheSettings_AndRejectsInvalidValues()
    {
        var user = await LearnerAsync();
        var service = Service(user);

        var saved = (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, "07:45", [1, 5], "Europe/Paris", true), Ct)).Data!;

        saved.Enabled.ShouldBeTrue();
        saved.Time.ShouldBe("07:45");
        saved.Days.ShouldBe([1, 5]);
        saved.TimeZone.ShouldBe("Europe/Paris");
        saved.WeeklyReport.ShouldBeTrue();
        var reloaded = (await Service(user).GetAsync(Ct)).Data!;
        reloaded.Time.ShouldBe("07:45");
        reloaded.Days.ShouldBe([1, 5]);

        (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, "07:40", null, null, false), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, "7h", null, null, false), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, null, [], null, false), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, null, [8], null, false), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await service.UpdateAsync(new UpdateReminderSettingsRequest(true, null, null, "Mars/Olympus", false), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
    }

    [Fact]
    public async Task Subscribe_AddsOrMovesTheDevice_AndUnsubscribeRemovesIt()
    {
        var user = await LearnerAsync();
        var other = await LearnerAsync();
        var endpoint = Endpoint();

        (await Service(other).SubscribeAsync(Subscription(endpoint), Ct)).Success.ShouldBeTrue();
        var mine = (await Service(user).SubscribeAsync(Subscription(endpoint, "Firefox"), Ct)).Data!;

        mine.Devices.ShouldHaveSingleItem().UserAgent.ShouldBe("Firefox");
        (await Service(other).GetAsync(Ct)).Data!.Devices.ShouldBeEmpty();

        (await Service(user).UnsubscribeAsync(endpoint, Ct)).Data!.Devices.ShouldBeEmpty();
        (await Service(user).SubscribeAsync(Subscription("http://insecure.example/x"), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await Service(user).SubscribeAsync(new SubscribeRequest(Endpoint(), null, null), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.InvalidRequest);
        (await Service(user, new PushOptions()).SubscribeAsync(Subscription(Endpoint()), Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.Unavailable);
    }

    [Fact]
    public async Task SendTest_DeliversToEachDevice_AndDropsExpiredOnes()
    {
        var user = await LearnerAsync();
        (await Service(user).SendTestAsync(Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.NoDevice);
        var alive = Endpoint();
        var gone = Endpoint();
        await Service(user).SubscribeAsync(Subscription(alive), Ct);
        await Service(user).SubscribeAsync(Subscription(gone), Ct);
        sender.Gone.Add(gone);

        var result = (await Service(user).SendTestAsync(Ct)).Data!;

        result.ShouldBe(new PushTestDto(1, 2));
        (await Service(user).GetAsync(Ct)).Data!.Devices.ShouldHaveSingleItem().Endpoint.ShouldBe(alive);
        (await Service(user, new PushOptions()).SendTestAsync(Ct)).ErrorCode.ShouldBe(ReminderErrorCodes.Unavailable);
    }

    [Fact]
    public async Task SendDue_SendsTheReportAndTheReminder_OncePerDay()
    {
        var user = await LearnerAsync();
        var endpoint = await SubscribedAsync(user, enabled: true, weeklyReport: true);
        learning.Set(user.Id, due: 12, newRemaining: 5, streak: 6, studiedToday: false, daysStudied: 4, newlyAcquired: 23);

        await Service(user).SendDueAsync(Ct);
        await Service(user).SendDueAsync(Ct);

        var sent = sender.SentTo(endpoint);
        sent.Select(m => m.Title).ShouldBe(["Ton bilan de la semaine", "C'est l'heure de ta session"]);
        sent[1].Body.ShouldBe("12 cartes à réviser et 5 mots nouveaux — garde ta série de 6 jours");
        await using var context = database.CreateContext();
        var settings = await context.ReminderSettings.SingleAsync(s => s.UserId == user.Id, Ct);
        settings.LastReminderOn.ShouldBe(new DateOnly(2026, 12, 21));
        settings.LastReportOn.ShouldBe(new DateOnly(2026, 12, 21));
    }

    [Fact]
    public async Task SendDue_SkipsTheReminder_WhenAlreadyStudiedOrNothingToDo()
    {
        var studied = await LearnerAsync();
        var idle = await LearnerAsync();
        var studiedEndpoint = await SubscribedAsync(studied, enabled: true, weeklyReport: false);
        var idleEndpoint = await SubscribedAsync(idle, enabled: true, weeklyReport: true);
        learning.Set(studied.Id, due: 3, newRemaining: 0, streak: 2, studiedToday: true, daysStudied: 2, newlyAcquired: 0);
        learning.Set(idle.Id, due: 0, newRemaining: 0, streak: 0, studiedToday: false, daysStudied: 0, newlyAcquired: 0);

        await Service(studied).SendDueAsync(Ct);

        sender.SentTo(studiedEndpoint).ShouldBeEmpty();
        sender.SentTo(idleEndpoint).ShouldBeEmpty();
    }

    [Fact]
    public async Task SendDue_WaitsForTheChosenTime_AndSkipsDisabledAccounts()
    {
        var early = await LearnerAsync();
        var disabled = await LearnerAsync();
        var earlyEndpoint = await SubscribedAsync(early, enabled: true, weeklyReport: false, time: "20:00");
        var disabledEndpoint = await SubscribedAsync(disabled, enabled: true, weeklyReport: false);
        learning.Set(early.Id, due: 3, newRemaining: 0, streak: 0, studiedToday: false, daysStudied: 1, newlyAcquired: 0);
        learning.Set(disabled.Id, due: 3, newRemaining: 0, streak: 0, studiedToday: false, daysStudied: 1, newlyAcquired: 0);
        await using (var context = database.CreateContext())
        {
            await context.Users.Where(u => u.Id == disabled.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDisabled, true), Ct);
        }

        await Service(early).SendDueAsync(Ct);
        sender.SentTo(earlyEndpoint).ShouldBeEmpty();
        sender.SentTo(disabledEndpoint).ShouldBeEmpty();

        clock.Advance(TimeSpan.FromHours(1));
        await Service(early).SendDueAsync(Ct);
        sender.SentTo(earlyEndpoint).ShouldHaveSingleItem().Body.ShouldBe("3 cartes à réviser");
    }

    private async Task<string> SubscribedAsync(User user, bool enabled, bool weeklyReport, string time = "19:00")
    {
        var endpoint = Endpoint();
        var service = Service(user);
        (await service.UpdateAsync(new UpdateReminderSettingsRequest(enabled, time, null, "Europe/Paris", weeklyReport), Ct)).Success.ShouldBeTrue();
        (await service.SubscribeAsync(Subscription(endpoint), Ct)).Success.ShouldBeTrue();
        return endpoint;
    }

    private static string Endpoint() => $"https://push.example.com/{Guid.NewGuid():N}";

    private static SubscribeRequest Subscription(string endpoint, string? userAgent = null)
        => new(endpoint, new PushSubscriptionKeys("p256dh-key", "auth-key"), userAgent);

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    private ReminderService Service(User user, PushOptions? options = null)
        => new(
            database.CreateContext(),
            new TestActor(ActorType.User, user.Id),
            learning,
            learning,
            sender,
            OptionsFactory.Create(options ?? Configured),
            clock);

    /// <summary>Enregistre les notifications au lieu de les envoyer ; les adresses de <see cref="Gone"/> sont expirées.</summary>
    private sealed class FakePushSender : IPushSender
    {
        private readonly List<(string Endpoint, PushMessage Message)> sent = [];

        public HashSet<string> Gone { get; } = [];

        public List<PushMessage> SentTo(string endpoint) => sent.Where(s => s.Endpoint == endpoint).Select(s => s.Message).ToList();

        public Task<PushDelivery> SendAsync(PushSubscription subscription, PushMessage message, CancellationToken ct)
        {
            if (Gone.Contains(subscription.Endpoint))
            {
                return Task.FromResult(PushDelivery.Gone);
            }

            sent.Add((subscription.Endpoint, message));
            return Task.FromResult(PushDelivery.Delivered);
        }
    }

    /// <summary>Session et tableau de bord simulés : seuls les compteurs utiles aux rappels comptent.</summary>
    private sealed class FakeLearning : IStudySessionService, IDashboardService
    {
        private readonly Dictionary<Guid, (int Due, int New, int Streak, bool Studied, int Days, int Acquired)> state = [];

        public void Set(Guid userId, int due, int newRemaining, int streak, bool studiedToday, int daysStudied, int newlyAcquired)
            => state[userId] = (due, newRemaining, streak, studiedToday, daysStudied, newlyAcquired);

        Task<StudySessionDto> IStudySessionService.ForUserAsync(Guid userId, string? timeZone, CancellationToken ct)
        {
            var s = state.GetValueOrDefault(userId);
            return Task.FromResult(new StudySessionDto(new StudyCountsDto(s.Due, s.New, 0, 0, 0), new StudyStepDto(StudyStepKind.Done)));
        }

        Task<DashboardDto> IDashboardService.ForUserAsync(Guid userId, string? timeZone, CancellationToken ct)
        {
            var s = state.GetValueOrDefault(userId);
            var period = new PeriodStatsDto(0, null, 0, 0);
            return Task.FromResult(new DashboardDto(
                s.Streak,
                s.Streak,
                s.Studied,
                new LevelStanding(CefrLevel.A1, null, 0, []),
                new WeekSummaryDto(0, 0, s.Acquired, 0, s.Days, []),
                period,
                period,
                null,
                [],
                [],
                new WordCountsDto(0, 0, 0, 0, 0)));
        }

        public Task<ApiResponse<StudySessionDto>> GetAsync(string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<StudySessionDto>> MarkSeenAsync(Guid itemId, string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<StudySessionDto>> MarkLessonSeenAsync(Guid lessonId, string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<StudySessionDto>> AnswerAsync(Guid cardId, AnswerCardRequest request, string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<CheckAnswerDto>> CheckAsync(Guid cardId, CheckAnswerRequest request, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<DashboardDto>> GetDashboardAsync(string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<ProgressSummaryDto>> GetSummaryAsync(string? timeZone, CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<IReadOnlyList<DomainProgressDto>>> GetDomainsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<ApiResponse<IReadOnlyList<WeakItemDto>>> GetWeakItemsAsync(string? timeZone, CancellationToken ct) => throw new NotSupportedException();
    }
}
