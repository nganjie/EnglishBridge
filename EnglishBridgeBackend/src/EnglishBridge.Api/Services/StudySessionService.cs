using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Ordre d'une session : cartes dues (les plus en retard d'abord, révisions dans la limite du quota du jour),
/// puis un élément nouveau, puis une carte en apprentissage due dans les <see cref="EarlyWindow"/> qui viennent
/// (la moins récemment vue d'abord, pour ne pas reposer aussitôt la carte qu'on vient de rater).
/// </summary>
public sealed class StudySessionService(
    EnglishBridgeDataContext db,
    ICurrentUserService user,
    IFsrsScheduler fsrs,
    IAnswerChecker checker,
    IQuestionBuilder questionBuilder,
    IOptions<LearningOptions> options,
    IOptions<TestsOptions> testsOptions,
    TimeProvider clock) : IStudySessionService
{
    /// <summary>La carte « produire » d'un élément nouveau arrive après d'autres étapes.</summary>
    private static readonly TimeSpan ProduceDelay = TimeSpan.FromMinutes(5);

    /// <summary>La carte « écouter » arrive après la carte « produire » (spec revision-a-la-demande, A6).</summary>
    private static readonly TimeSpan ListenDelay = TimeSpan.FromMinutes(10);

    /// <summary>Transcriptions vérifiées au plus pour une carte « dire ».</summary>
    private const int MaxAlternatives = 5;

    /// <summary>La carte « dire » arrive après les autres (spec prononciation, PR6).</summary>
    private static readonly TimeSpan SpeakDelay = TimeSpan.FromMinutes(15);

    /// <summary>En fin de session, une carte en apprentissage due d'ici là est posée en avance plutôt que d'attendre.</summary>
    private static readonly TimeSpan EarlyWindow = TimeSpan.FromMinutes(20);

    public async Task<ApiResponse<StudySessionDto>> GetAsync(string? timeZone, CancellationToken ct)
        => user.ActorId is { } userId
            ? ApiResponse<StudySessionDto>.Ok(await BuildAsync(userId, timeZone, ct))
            : ApiResponse<StudySessionDto>.Fail(AuthErrorCodes.Unauthenticated);

    public async Task<ApiResponse<StudySessionDto>> MarkSeenAsync(Guid itemId, string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<StudySessionDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!await VisibleItems().AnyAsync(i => i.Id == itemId, ct))
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.ItemNotFound);
        }

        if (!await db.ReviewCards.AnyAsync(c => c.UserId == userId && c.ItemId == itemId, ct))
        {
            var now = clock.GetUtcNow();
            var cards = new[]
            {
                NewCard(userId, itemId, Skill.Recognize, now, now),
                NewCard(userId, itemId, Skill.Produce, now + ProduceDelay, now),
                NewCard(userId, itemId, Skill.Listen, now + ListenDelay, now),
                NewCard(userId, itemId, Skill.Speak, now + SpeakDelay, now),
            };
            db.ReviewCards.AddRange(cards);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Double envoi : les cartes viennent d'être créées par l'autre requête.
                foreach (var card in cards)
                {
                    db.Entry(card).State = EntityState.Detached;
                }
            }
        }

        return ApiResponse<StudySessionDto>.Ok(await BuildAsync(userId, timeZone, ct));
    }

    public async Task<ApiResponse<StudySessionDto>> MarkLessonSeenAsync(Guid lessonId, string? timeZone, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<StudySessionDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (!await VisibleLessons().AnyAsync(l => l.Id == lessonId, ct))
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.LessonNotFound);
        }

        if (!await db.LessonViews.AnyAsync(v => v.UserId == userId && v.LessonId == lessonId, ct))
        {
            var view = new LessonView { UserId = userId, LessonId = lessonId, SeenAt = clock.GetUtcNow() };
            db.LessonViews.Add(view);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                db.Entry(view).State = EntityState.Detached;
            }
        }

        return ApiResponse<StudySessionDto>.Ok(await BuildAsync(userId, timeZone, ct));
    }

    public async Task<ApiResponse<StudySessionDto>> AnswerAsync(Guid cardId, AnswerCardRequest request, string? timeZone, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<StudySessionDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        if (request.Rating is not { } rating || !Enum.IsDefined(rating))
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.InvalidRequest);
        }

        var card = await VisibleCards(userId).FirstOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.CardNotFound);
        }

        var now = clock.GetUtcNow();
        var answerable = card.Due <= now || (card.State != CardState.Review && card.Due <= now + EarlyWindow);
        if (card.Reps != request.Reps || !answerable)
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.CardNotDue);
        }

        db.ReviewLogs.Add(fsrs.Apply(card, rating, now, ReviewOrigin.Session, request.DurationMs));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<StudySessionDto>.Fail(StudyErrorCodes.CardNotDue);
        }

        return ApiResponse<StudySessionDto>.Ok(await BuildAsync(userId, timeZone, ct));
    }

    public async Task<ApiResponse<CheckAnswerDto>> CheckAsync(Guid cardId, CheckAnswerRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<CheckAnswerDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var card = await VisibleCards(userId).AsNoTracking()
            .Where(c => c.Id == cardId)
            .Select(c => new { c.Skill, c.Item!.English })
            .FirstOrDefaultAsync(ct);
        if (card is null)
        {
            return ApiResponse<CheckAnswerDto>.Fail(StudyErrorCodes.CardNotFound);
        }

        if (card.Skill is not (Skill.Produce or Skill.Listen or Skill.Speak))
        {
            return ApiResponse<CheckAnswerDto>.Fail(StudyErrorCodes.InvalidRequest);
        }

        // Carte « dire » : compris si l'une des transcriptions proposées correspond (PR2).
        var answers = card.Skill == Skill.Speak
            ? new[] { request.Answer ?? string.Empty }.Concat((request.Alternatives ?? []).Take(MaxAlternatives))
            : [request.Answer ?? string.Empty];
        return ApiResponse<CheckAnswerDto>.Ok(new CheckAnswerDto(answers.Any(a => checker.IsCorrect(a, card.English)), card.English));
    }

    public Task<StudySessionDto> ForUserAsync(Guid userId, string? timeZone, CancellationToken ct) => BuildAsync(userId, timeZone, ct);

    private async Task<StudySessionDto> BuildAsync(Guid userId, string? timeZone, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var dayStart = StudyDay.Start(now, timeZone);
        var settings = options.Value;

        var today = await (
                from log in db.ReviewLogs
                join card in db.ReviewCards on log.CardId equals card.Id
                where card.UserId == userId && log.ReviewedAt >= dayStart && log.Origin == ReviewOrigin.Session
                select new { log.Rating, log.StateBefore })
            .ToListAsync(ct);
        var newSeen = await db.ReviewCards.CountAsync(c => c.UserId == userId && c.Skill == Skill.Recognize && c.CreatedAt >= dayStart, ct);
        var reviewQuota = Math.Max(0, settings.MaxReviewsPerDay - today.Count(l => l.StateBefore == CardState.Review));
        var newQuota = Math.Max(0, settings.NewItemsPerDay - newSeen);

        var visible = VisibleCards(userId).AsNoTracking();
        var dueLearning = await visible.CountAsync(c => c.State != CardState.Review && c.Due <= now, ct);
        var dueReviews = Math.Min(reviewQuota, await visible.CountAsync(c => c.State == CardState.Review && c.Due <= now, ct));
        var gate = await LevelGates.GateAsync(db, userId, ct);
        var newRemaining = newQuota == 0 ? 0 : Math.Min(newQuota, await (await NewCandidatesAsync(userId, gate, ct)).CountAsync(ct));
        var counts = new StudyCountsDto(
            dueLearning + dueReviews,
            newRemaining,
            today.Count,
            today.Count(l => l.Rating != ReviewRating.Again),
            newSeen);

        var withItem = visible.Include(c => c.Item!).ThenInclude(i => i.Theme);
        var due = await withItem
            .Where(c => c.Due <= now && (c.State != CardState.Review || reviewQuota > 0))
            .OrderBy(c => c.Due).ThenBy(c => c.Id)
            .FirstOrDefaultAsync(ct);
        if (due is not null)
        {
            return new StudySessionDto(counts, CardStep(due, now));
        }

        var item = newQuota > 0 ? await NextNewItemAsync(userId, gate, ct) : null;
        if (item is not null)
        {
            // Q11 : les mini-cours du thème et du niveau, pas encore vus, passent avant l'élément.
            var lesson = await VisibleLessons()
                .Where(l => l.ThemeId == item.ThemeId && l.Level == item.Level && !db.LessonViews.Any(v => v.UserId == userId && v.LessonId == l.Id))
                .OrderBy(l => l.CreatedAt).ThenBy(l => l.Id)
                .Select(LessonService.ToDto)
                .FirstOrDefaultAsync(ct);
            if (lesson is not null)
            {
                var exercises = await DailyQuiz.LessonExercisesAsync(db, questionBuilder, lesson.Id, ct);
                return new StudySessionDto(counts, new StudyStepDto(StudyStepKind.Lesson, Lesson: new StudyLessonDto(lesson, exercises)));
            }

            return new StudySessionDto(counts, new StudyStepDto(StudyStepKind.Present, ToDto(item)));
        }

        // P9 : plus rien de nouveau ici, mais du contenu attend au-dessus du premier niveau non validé.
        var locked = newQuota > 0 && gate.Frontier is { } frontier && await UnseenItems(userId).AnyAsync(i => i.Level > frontier, ct)
            ? gate.Frontier
            : null;

        var early = await withItem
            .Where(c => c.State != CardState.Review && c.Due <= now + EarlyWindow)
            .OrderBy(c => c.LastReview.HasValue).ThenBy(c => c.LastReview).ThenBy(c => c.Due).ThenBy(c => c.Id)
            .FirstOrDefaultAsync(ct);
        if (early is not null)
        {
            return new StudySessionDto(counts, CardStep(early, now), locked);
        }

        var quiz = await DailyQuiz.IsDueAsync(db, userId, dayStart, testsOptions.Value.QuizMinItems, ct);
        return new StudySessionDto(counts, new StudyStepDto(quiz ? StudyStepKind.Quiz : StudyStepKind.Done), locked);
    }

    /// <summary>
    /// Le thème choisi tant qu'il lui reste des éléments jamais vus (puis le choix est oublié) ; sinon le premier
    /// thème, dans l'ordre des domaines puis des thèmes, au niveau le plus bas où il reste du contenu (R4).
    /// </summary>
    private async Task<Item?> NextNewItemAsync(Guid userId, LevelGate gate, CancellationToken ct)
    {
        var unseen = UnseenItems(userId).AsNoTracking().Include(i => i.Theme);
        var focus = await db.LearningFocus.FirstOrDefaultAsync(f => f.UserId == userId, ct);
        if (focus is not null)
        {
            var chosen = await unseen.Where(i => i.ThemeId == focus.ThemeId && i.Level == focus.Level)
                .OrderBy(i => i.Id)
                .FirstOrDefaultAsync(ct);
            if (chosen is not null)
            {
                return chosen;
            }

            db.LearningFocus.Remove(focus);
            await db.SaveChangesAsync(ct);
        }

        return await AllowedBy(unseen, gate)
            .OrderBy(i => i.Level)
            .ThenBy(i => i.Theme!.Domain!.Position)
            .ThenBy(i => i.Theme!.Position)
            .ThenBy(i => i.Id)
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>Éléments que la porte des niveaux laisse présenter (P5, P9).</summary>
    private static IQueryable<Item> AllowedBy(IQueryable<Item> items, LevelGate gate)
    {
        var start = gate.Start;
        var allowed = items.Where(i => i.Level >= start);
        return gate.Frontier is { } frontier ? allowed.Where(i => i.Level <= frontier) : allowed;
    }

    /// <summary>Éléments nouveaux présentables : ceux que la porte laisse passer, plus ceux du thème choisi (le focus passe outre).</summary>
    private async Task<IQueryable<Item>> NewCandidatesAsync(Guid userId, LevelGate gate, CancellationToken ct)
    {
        var focus = await db.LearningFocus.AsNoTracking().FirstOrDefaultAsync(f => f.UserId == userId, ct);
        var allowed = AllowedBy(UnseenItems(userId), gate);
        return focus is null
            ? allowed
            : allowed.Union(UnseenItems(userId).Where(i => i.ThemeId == focus.ThemeId && i.Level == focus.Level));
    }

    /// <summary>Éléments validés dont le thème et le domaine sont actifs.</summary>
    private IQueryable<Item> VisibleItems()
        => db.Items.Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive);

    private IQueryable<Lesson> VisibleLessons()
        => db.Lessons.AsNoTracking().Where(l => l.Status == ContentStatus.Validated && l.Theme!.IsActive && l.Theme.Domain!.IsActive);

    private IQueryable<Item> UnseenItems(Guid userId)
        => VisibleItems().Where(i => !db.ReviewCards.Any(c => c.UserId == userId && c.ItemId == i.Id));

    /// <summary>Cartes de l'apprenant dont l'élément est encore validé ; les autres sont ignorées sans être supprimées.</summary>
    private IQueryable<ReviewCard> VisibleCards(Guid userId)
        => db.ReviewCards.Where(c => c.UserId == userId && c.Item!.Status == ContentStatus.Validated && c.Item.DeletedAt == null);

    private StudyStepDto CardStep(ReviewCard card, DateTimeOffset now)
    {
        return new StudyStepDto(StudyStepKind.Card, ToDto(card.Item!), fsrs.ToDto(card, now));
    }

    private static ReviewCard NewCard(Guid userId, Guid itemId, Skill skill, DateTimeOffset due, DateTimeOffset now)
    {
        var fresh = FsrsCard.New(due);
        return new ReviewCard
        {
            UserId = userId,
            ItemId = itemId,
            Skill = skill,
            State = fresh.State,
            Step = fresh.Step,
            Due = due,
            CreatedAt = now,
        };
    }

    private static StudyItemDto ToDto(Item item) => CardReviews.ToStudyItem(item);
}
