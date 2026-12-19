using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EnglishBridge.Tests.Services;

/// <summary>
/// Base propre à cette classe : le choix automatique du thème en cours parcourt tout le contenu,
/// que les autres classes de tests ne doivent pas perturber.
/// </summary>
public sealed class StudySessionServiceTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>
{
    // Lundi 5 janvier 2026, 10 h UTC (11 h à Paris).
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero));

    // Quota de nouveaux à 1 par défaut : une fois le thème choisi épuisé, la session ne déborde pas
    // sur le contenu créé par les autres tests de la classe.
    private int newItemsPerDay = 1;

    // Mini-quiz hors de portée par défaut : les tests de la file se terminent sur « terminé ».
    private int quizMinItems = 1000;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewItem_IsPresented_ThenRecognize_ThenProduceLater_ThenListen_ThenSpeak()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var item = (await ItemsAsync(theme.Id)).Single();

        var session = await GetAsync(user);
        session.Step.Kind.ShouldBe(StudyStepKind.Present);
        session.Step.Item!.Id.ShouldBe(item.Id);
        session.Counts.NewRemaining.ShouldBe(1);

        session = await SeenAsync(user, item.Id);
        session.Step.Kind.ShouldBe(StudyStepKind.Card);
        session.Step.Card!.Skill.ShouldBe(Skill.Recognize);
        session.Step.Card.Intervals.Select(i => i.Rating).ShouldBe([ReviewRating.Again, ReviewRating.Hard, ReviewRating.Good, ReviewRating.Easy]);
        session.Counts.NewSeen.ShouldBe(1);

        session = await AnswerAsync(user, session.Step.Card, ReviewRating.Easy);

        // La carte « produire » n'est due que 5 minutes plus tard : la session la propose en avance.
        session.Step.Kind.ShouldBe(StudyStepKind.Card);
        session.Step.Card!.Skill.ShouldBe(Skill.Produce);

        session = await AnswerAsync(user, session.Step.Card, ReviewRating.Easy);

        // La carte « écouter » arrive après « produire » (spec revision-a-la-demande, A6).
        session.Step.Kind.ShouldBe(StudyStepKind.Card);
        session.Step.Card!.Skill.ShouldBe(Skill.Listen);

        session = await AnswerAsync(user, session.Step.Card, ReviewRating.Easy);

        // La carte « dire » vient en dernier (spec prononciation, PR6).
        session.Step.Kind.ShouldBe(StudyStepKind.Card);
        session.Step.Card!.Skill.ShouldBe(Skill.Speak);

        session = await AnswerAsync(user, session.Step.Card, ReviewRating.Easy);
        session.Step.Kind.ShouldBe(StudyStepKind.Done);
        session.Counts.ShouldBe(new StudyCountsDto(Due: 0, NewRemaining: 0, Reviewed: 4, Correct: 4, NewSeen: 1));
    }

    [Fact]
    public async Task Seen_Twice_CreatesTheCardsOnce()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var item = (await ItemsAsync(theme.Id)).Single();

        await SeenAsync(user, item.Id);
        await SeenAsync(user, item.Id);

        await using var context = database.CreateContext();
        (await context.ReviewCards.CountAsync(c => c.UserId == user.Id, Ct)).ShouldBe(4);
    }

    [Fact]
    public async Task Seen_ItemNotValidated_IsRefused()
    {
        var (user, theme) = await LearnerWithFocusAsync(0);
        var draft = await ContentSamples.AddItemAsync(database, theme.Id, "draft", Ct, ContentStatus.PendingReview);

        var result = await Service(user).MarkSeenAsync(draft.Id, null, Ct);

        result.ErrorCode.ShouldBe(StudyErrorCodes.ItemNotFound);
    }

    [Fact]
    public async Task AgainCard_ComesBackInTheSameSession()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var session = await SeenAsync(user, (await ItemsAsync(theme.Id)).Single().Id);

        var recognize = session.Step.Card!;
        session = await AnswerAsync(user, recognize, ReviewRating.Again);
        session = await AnswerAsync(user, session.Step.Card!, ReviewRating.Easy); // produire
        session = await AnswerAsync(user, session.Step.Card!, ReviewRating.Easy); // écouter
        session = await AnswerAsync(user, session.Step.Card!, ReviewRating.Easy); // dire

        session.Step.Kind.ShouldBe(StudyStepKind.Card);
        session.Step.Card!.Id.ShouldBe(recognize.Id);
    }

    [Fact]
    public async Task DueReviews_ComeBeforeNewItems_MostOverdueFirst()
    {
        var (user, theme) = await LearnerWithFocusAsync(3);
        var items = await ItemsAsync(theme.Id);
        await AddReviewCardAsync(user, items[0], due: clock.GetUtcNow().AddDays(-1));
        var mostOverdue = await AddReviewCardAsync(user, items[1], due: clock.GetUtcNow().AddDays(-5));

        var session = await GetAsync(user);

        session.Step.Card!.Id.ShouldBe(mostOverdue.Id);
        session.Counts.Due.ShouldBe(2);
        session.Counts.NewRemaining.ShouldBe(1);
    }

    [Fact]
    public async Task ReviewCardNotDue_IsRefused_AndSoIsADoubleAnswer()
    {
        var (user, theme) = await LearnerWithFocusAsync(2);
        var items = await ItemsAsync(theme.Id);
        var later = await AddReviewCardAsync(user, items[0], due: clock.GetUtcNow().AddDays(3));
        var due = await AddReviewCardAsync(user, items[1], due: clock.GetUtcNow().AddDays(-1));

        (await Service(user).AnswerAsync(later.Id, new AnswerCardRequest(ReviewRating.Good, 3), null, Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.CardNotDue);

        (await Service(user).AnswerAsync(due.Id, new AnswerCardRequest(ReviewRating.Again, 3), null, Ct)).Success.ShouldBeTrue();
        (await Service(user).AnswerAsync(due.Id, new AnswerCardRequest(ReviewRating.Again, 3), null, Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.CardNotDue);
    }

    [Fact]
    public async Task Answer_UpdatesTheCardWithFsrs_AndWritesTheLog()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var card = await AddReviewCardAsync(user, (await ItemsAsync(theme.Id)).Single(), due: clock.GetUtcNow().AddDays(-1));

        await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Again, 3, 4200), null, Ct);

        await using var context = database.CreateContext();
        var saved = await context.ReviewCards.SingleAsync(c => c.Id == card.Id, Ct);
        saved.State.ShouldBe(CardState.Relearning);
        saved.Reps.ShouldBe(4);
        saved.Lapses.ShouldBe(1);
        saved.Due.ShouldBe(clock.GetUtcNow().AddMinutes(10));
        var log = await context.ReviewLogs.SingleAsync(l => l.CardId == card.Id, Ct);
        log.Rating.ShouldBe(ReviewRating.Again);
        log.StateBefore.ShouldBe(CardState.Review);
        log.DurationMs.ShouldBe(4200);
        log.DueAfter.ShouldBe(saved.Due);
    }

    [Fact]
    public async Task OtherLearnersCard_IsNotFound()
    {
        var (owner, theme) = await LearnerWithFocusAsync(1);
        var card = await AddReviewCardAsync(owner, (await ItemsAsync(theme.Id)).Single(), due: clock.GetUtcNow().AddDays(-1));
        var stranger = await LearnerAsync();

        (await Service(stranger).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Good, 3), null, Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.CardNotFound);
        (await Service(stranger).CheckAsync(card.Id, new CheckAnswerRequest("x"), Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.CardNotFound);
    }

    [Fact]
    public async Task Check_ComparesTheAnswer_OnProduceListenAndSpeakCardsOnly()
    {
        var (user, theme) = await LearnerWithFocusAsync(0);
        var item = await ContentSamples.AddItemAsync(database, theme.Id, "I'm hungry", Ct);
        var produce = await AddReviewCardAsync(user, item, clock.GetUtcNow(), Skill.Produce);
        var recognize = await AddReviewCardAsync(user, item, clock.GetUtcNow(), Skill.Recognize);
        var listen = await AddReviewCardAsync(user, item, clock.GetUtcNow(), Skill.Listen);
        var speak = await AddReviewCardAsync(user, item, clock.GetUtcNow(), Skill.Speak);

        (await Service(user).CheckAsync(produce.Id, new CheckAnswerRequest("i am hungry"), Ct)).Data
            .ShouldBe(new CheckAnswerDto(true, "I'm hungry"));
        (await Service(user).CheckAsync(produce.Id, new CheckAnswerRequest("I was hungry"), Ct)).Data!.Correct.ShouldBeFalse();
        (await Service(user).CheckAsync(listen.Id, new CheckAnswerRequest("I'm hungry."), Ct)).Data!.Correct.ShouldBeTrue();
        (await Service(user).CheckAsync(recognize.Id, new CheckAnswerRequest("I'm hungry"), Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.InvalidRequest);

        // Carte « dire » : compris si l'une des transcriptions correspond (spec prononciation, PR2).
        (await Service(user).CheckAsync(speak.Id, new CheckAnswerRequest("I am angry", ["I'm hungry", "time hungry"]), Ct)).Data!.Correct.ShouldBeTrue();
        (await Service(user).CheckAsync(speak.Id, new CheckAnswerRequest("I am angry", ["I'm angry"]), Ct)).Data!.Correct.ShouldBeFalse();
        (await Service(user).CheckAsync(produce.Id, new CheckAnswerRequest("I was hungry", ["I'm hungry"]), Ct)).Data!.Correct.ShouldBeFalse();
    }

    [Fact]
    public async Task Quotas_LimitNewItemsAndReviewsPerDay()
    {
        var (user, theme) = await LearnerWithFocusAsync(5);
        var items = await ItemsAsync(theme.Id);
        foreach (var item in items.Take(3))
        {
            await AddReviewCardAsync(user, item, due: clock.GetUtcNow().AddDays(-2));
        }

        var service = Service(user, newItems: 1, maxReviewsPerDay: 2);
        var session = (await service.GetAsync(null, Ct)).Data!;
        session.Counts.Due.ShouldBe(2);
        session.Counts.NewRemaining.ShouldBe(1);

        session = await AnswerAsync(service, session.Step.Card!, ReviewRating.Good);
        session = await AnswerAsync(service, session.Step.Card!, ReviewRating.Good);

        // Plus de révision possible aujourd'hui : le nouvel élément, puis ses cartes, puis rien.
        session.Step.Kind.ShouldBe(StudyStepKind.Present);
        session = (await service.MarkSeenAsync(session.Step.Item!.Id, null, Ct)).Data!;
        for (var i = 0; i < 4; i++)
        {
            session = await AnswerAsync(service, session.Step.Card!, ReviewRating.Easy);
        }

        session.Step.Kind.ShouldBe(StudyStepKind.Done);
        session.Counts.Due.ShouldBe(0);
        session.Counts.NewRemaining.ShouldBe(0);

        clock.Advance(TimeSpan.FromDays(1));
        // Le lendemain, les quotas repartent : la troisième révision, laissée de côté hier, et un nouvel élément.
        session = (await service.GetAsync(null, Ct)).Data!;
        session.Counts.Due.ShouldBe(1);
        session.Counts.NewRemaining.ShouldBe(1);
    }

    [Fact]
    public async Task Day_IsCountedInTheLearnersTimeZone()
    {
        var (user, theme) = await LearnerWithFocusAsync(3);
        var service = Service(user, newItems: 1);
        var items = await ItemsAsync(theme.Id);

        // Vu lundi à 14 h 30 UTC (23 h 30 à Tokyo) ; à 15 h 30 UTC, c'est encore lundi à Londres, déjà mardi à Tokyo.
        clock.SetUtcNow(new DateTimeOffset(2026, 1, 5, 14, 30, 0, TimeSpan.Zero));
        await service.MarkSeenAsync(items[0].Id, "Europe/London", Ct);

        clock.SetUtcNow(new DateTimeOffset(2026, 1, 5, 15, 30, 0, TimeSpan.Zero));
        (await service.GetAsync("Europe/London", Ct)).Data!.Counts.NewSeen.ShouldBe(1);
        (await service.GetAsync("Asia/Tokyo", Ct)).Data!.Counts.NewSeen.ShouldBe(0);
        (await service.GetAsync("Not/AZone", Ct)).Data!.Counts.NewSeen.ShouldBe(1);
    }

    [Fact]
    public async Task HiddenItems_AreIgnored_ButTheirCardsAreKept()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var item = (await ItemsAsync(theme.Id)).Single();
        var card = await AddReviewCardAsync(user, item, due: clock.GetUtcNow().AddDays(-1));

        await using (var context = database.CreateContext(TestActor.Admin))
        {
            var tracked = await context.Items.SingleAsync(i => i.Id == item.Id, Ct);
            tracked.Status = ContentStatus.PendingReview;
            await context.SaveChangesAsync(Ct);
        }

        var session = await GetAsync(user);
        session.Step.Card.ShouldBeNull();
        session.Counts.Due.ShouldBe(0);
        (await Service(user).AnswerAsync(card.Id, new AnswerCardRequest(ReviewRating.Good, 3), null, Ct)).ErrorCode
            .ShouldBe(StudyErrorCodes.CardNotFound);
        await using var check = database.CreateContext();
        (await check.ReviewCards.AnyAsync(c => c.Id == card.Id, Ct)).ShouldBeTrue();
    }

    [Fact]
    public async Task CurrentTheme_IsTheFirstThemeWithUnseenItems_AtTheLowestLevel_AndFocusWinsUntilExhausted()
    {
        newItemsPerDay = 10;
        var user = await LearnerAsync();
        Domain domain;
        Theme first, second, chosen;
        await using (var context = database.CreateContext(TestActor.Admin))
        {
            // Position très basse : ce domaine passe avant ceux des autres tests de la classe.
            domain = new Domain { Name = ContentSamples.UniqueName("Premier"), Position = -1000 };
            first = new Theme { Domain = domain, Name = ContentSamples.UniqueName("T1"), Position = 0, IsActive = true };
            second = new Theme { Domain = domain, Name = ContentSamples.UniqueName("T2"), Position = 1, IsActive = true };
            chosen = new Theme { Domain = domain, Name = ContentSamples.UniqueName("T3"), Position = 2, IsActive = true };
            context.Themes.AddRange(first, second, chosen);
            context.Items.Add(Level(ContentSamples.NewItem(first.Id, "first-a2"), CefrLevel.A2));
            context.Items.Add(ContentSamples.NewItem(second.Id, "second-a1"));
            context.Items.Add(Level(ContentSamples.NewItem(chosen.Id, "chosen-b1"), CefrLevel.B1));
            await context.SaveChangesAsync(Ct);
        }

        // A1 d'abord, même dans un thème placé après.
        (await GetAsync(user)).Step.Item!.English.ShouldBe("second-a1");

        // Le thème choisi passe d'abord.
        await new ProgressService(database.CreateContext(), Actor(user), Options(), clock).SetFocusAsync(new SetFocusRequest(chosen.Id, CefrLevel.B1), Ct);
        var session = await GetAsync(user);
        session.Step.Item!.English.ShouldBe("chosen-b1");

        // Épuisé : retour au parcours automatique (avant même la carte « produire », due dans 5 minutes),
        // et le choix est oublié.
        session = await SeenAsync(user, session.Step.Item.Id);
        session = await AnswerAsync(user, session.Step.Card!, ReviewRating.Easy);
        session.Step.Kind.ShouldBe(StudyStepKind.Present);
        session.Step.Item!.English.ShouldBe("second-a1");
        await using var check = database.CreateContext();
        (await check.LearningFocus.AnyAsync(f => f.UserId == user.Id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Lesson_IsPresentedOnceBeforeTheFirstNewItemOfItsLevel()
    {
        var (user, theme) = await LearnerWithFocusAsync(1);
        var lesson = await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A1, Ct);
        await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A1, Ct, ContentStatus.PendingReview);
        await ContentSamples.AddLessonAsync(database, theme.Id, CefrLevel.A2, Ct);
        var exercise = await ContentSamples.AddExerciseAsync(database, theme.Id, Ct, lessonId: lesson.Id);
        await ContentSamples.AddExerciseAsync(database, theme.Id, Ct, ContentStatus.PendingReview, lessonId: lesson.Id);

        var session = await GetAsync(user);
        session.Step.Kind.ShouldBe(StudyStepKind.Lesson);
        session.Step.Lesson!.Lesson.Id.ShouldBe(lesson.Id);
        session.Step.Lesson.Exercises.ShouldHaveSingleItem().ExerciseId.ShouldBe(exercise.Id);

        var service = Service(user);
        session = (await service.MarkLessonSeenAsync(lesson.Id, null, Ct)).Data!;
        (await service.MarkLessonSeenAsync(lesson.Id, null, Ct)).Success.ShouldBeTrue();
        session.Step.Kind.ShouldBe(StudyStepKind.Present);
        (await service.MarkLessonSeenAsync(Guid.NewGuid(), null, Ct)).ErrorCode.ShouldBe(StudyErrorCodes.LessonNotFound);
    }

    [Fact]
    public async Task Quiz_ProposedAtTheEnd_OnceEnoughItemsWereStudiedToday()
    {
        quizMinItems = 2;
        newItemsPerDay = 2;
        var (user, theme) = await LearnerWithFocusAsync(2);

        // Deux éléments vus et leurs cartes notées : la session se termine sur le mini-quiz.
        var session = await GetAsync(user);
        while (session.Step.Kind != StudyStepKind.Quiz && session.Step.Kind != StudyStepKind.Done)
        {
            session = session.Step.Kind == StudyStepKind.Present
                ? await SeenAsync(user, session.Step.Item!.Id)
                : await AnswerAsync(user, session.Step.Card!, ReviewRating.Easy);
        }

        session.Step.Kind.ShouldBe(StudyStepKind.Quiz);
        await using (var context = database.CreateContext())
        {
            context.TestResults.Add(new Entities.Data.TestResult { UserId = user.Id, Kind = EnglishBridge.Models.Tests.TestKind.SessionQuiz, StartedAt = clock.GetUtcNow(), CompletedAt = clock.GetUtcNow() });
            await context.SaveChangesAsync(Ct);
        }

        (await GetAsync(user)).Step.Kind.ShouldBe(StudyStepKind.Done);
        clock.Advance(TimeSpan.FromDays(1));
        (await GetAsync(user)).Step.Kind.ShouldNotBe(StudyStepKind.Quiz);
    }

    private static Item Level(Item item, CefrLevel level)
    {
        item.Level = level;
        return item;
    }

    private async Task<User> LearnerAsync()
    {
        await using var context = database.CreateContext();
        return await AccountSamples.CreateUserAsync(context, Ct);
    }

    /// <summary>Apprenant dont le thème choisi est un thème neuf de <paramref name="items"/> éléments A1.</summary>
    private async Task<(User User, Theme Theme)> LearnerWithFocusAsync(int items)
    {
        var user = await LearnerAsync();
        var theme = await ContentSamples.CreateThemeAsync(database, Ct);
        for (var i = 0; i < items; i++)
        {
            await ContentSamples.AddItemAsync(database, theme.Id, $"word {i}", Ct);
        }

        await using var context = database.CreateContext();
        context.LearningFocus.Add(new LearningFocus { UserId = user.Id, ThemeId = theme.Id, Level = CefrLevel.A1, UpdatedAt = clock.GetUtcNow() });
        await context.SaveChangesAsync(Ct);
        return (user, theme);
    }

    private async Task<List<Item>> ItemsAsync(Guid themeId)
    {
        await using var context = database.CreateContext();
        return await context.Items.AsNoTracking().Where(i => i.ThemeId == themeId).OrderBy(i => i.English).ToListAsync(Ct);
    }

    /// <summary>Carte déjà en Review (3 réponses, stabilité 10 jours).</summary>
    private async Task<ReviewCard> AddReviewCardAsync(User user, Item item, DateTimeOffset due, Skill skill = Skill.Recognize)
    {
        await using var context = database.CreateContext();
        var card = new ReviewCard
        {
            UserId = user.Id,
            ItemId = item.Id,
            Skill = skill,
            State = CardState.Review,
            Stability = 10,
            Difficulty = 5,
            Due = due,
            LastReview = due.AddDays(-10),
            Reps = 3,
            CreatedAt = due.AddDays(-30),
        };
        context.ReviewCards.Add(card);
        await context.SaveChangesAsync(Ct);
        return card;
    }

    private static TestActor Actor(User user) => new(ActorType.User, user.Id);

    private static IOptions<LearningOptions> Options(int newItemsPerDay = 10, int maxReviewsPerDay = 100)
        => Microsoft.Extensions.Options.Options.Create(new LearningOptions { NewItemsPerDay = newItemsPerDay, MaxReviewsPerDay = maxReviewsPerDay });

    private StudySessionService Service(User user, int? newItems = null, int maxReviewsPerDay = 100)
        => new(
            database.CreateContext(),
            Actor(user),
            new FsrsScheduler(),
            new AnswerChecker(),
            new QuestionBuilder(),
            Microsoft.Extensions.Options.Options.Create(new TestsOptions { QuizMinItems = quizMinItems }),
            TestSettings.Create(database, Options(newItems ?? newItemsPerDay, maxReviewsPerDay).Value),
            clock);

    private async Task<StudySessionDto> GetAsync(User user) => (await Service(user).GetAsync(null, Ct)).Data!;

    private async Task<StudySessionDto> SeenAsync(User user, Guid itemId) => (await Service(user).MarkSeenAsync(itemId, null, Ct)).Data!;

    private Task<StudySessionDto> AnswerAsync(User user, StudyCardDto card, ReviewRating rating) => AnswerAsync(Service(user), card, rating);

    private static async Task<StudySessionDto> AnswerAsync(StudySessionService service, StudyCardDto card, ReviewRating rating)
    {
        var result = await service.AnswerAsync(card.Id, new AnswerCardRequest(rating, card.Reps), null, Ct);
        result.Success.ShouldBeTrue(result.ErrorCode);
        return result.Data!;
    }
}
