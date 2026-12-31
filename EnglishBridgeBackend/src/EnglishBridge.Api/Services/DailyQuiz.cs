using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>Requêtes communes à la session et aux tests : contenu du jour, mini-quiz, exercices d'un mini-cours.</summary>
internal static class DailyQuiz
{
    /// <summary>Éléments validés vus (cartes créées) ou révisés en session depuis le début du jour.</summary>
    public static IQueryable<Guid> TodayItemIds(EnglishBridgeDataContext db, Guid userId, DateTimeOffset dayStart)
    {
        var reviewed =
            from log in db.ReviewLogs
            join card in db.ReviewCards on log.CardId equals card.Id
            where card.UserId == userId && log.ReviewedAt >= dayStart && log.Origin == ReviewOrigin.Session
            select card.ItemId;
        var created = db.ReviewCards.Where(c => c.UserId == userId && c.CreatedAt >= dayStart).Select(c => c.ItemId);
        return reviewed.Union(created)
            .Where(id => db.Items.Any(i => i.Id == id && i.Status == ContentStatus.Validated));
    }

    public static IQueryable<TestResult> TodayQuizzes(EnglishBridgeDataContext db, Guid userId, DateTimeOffset dayStart)
        => db.TestResults.Where(r => r.UserId == userId && r.Kind == TestKind.SessionQuiz && r.StartedAt >= dayStart);

    /// <summary>Le mini-quiz est proposé s'il n'a pas été terminé (ou passé) aujourd'hui et qu'assez d'éléments ont été travaillés.</summary>
    public static async Task<bool> IsDueAsync(EnglishBridgeDataContext db, Guid userId, DateTimeOffset dayStart, int minItems, CancellationToken ct)
        => !await TodayQuizzes(db, userId, dayStart).AnyAsync(r => r.CompletedAt != null, ct)
           && await TodayItemIds(db, userId, dayStart).CountAsync(ct) >= minItems;

    /// <summary>Exercices validés d'un mini-cours, prêts à afficher.</summary>
    public static async Task<List<LessonExerciseDto>> LessonExercisesAsync(EnglishBridgeDataContext db, IQuestionBuilder builder, Guid lessonId, CancellationToken ct)
    {
        var exercises = await db.Exercises.AsNoTracking()
            .Where(e => e.LessonId == lessonId && e.Status == ContentStatus.Validated)
            .OrderBy(e => e.CreatedAt).ThenBy(e => e.Id)
            .Select(TestService.ToQuestionExercise)
            .ToListAsync(ct);
        return exercises
            .Select((e, i) =>
            {
                var q = builder.FromExercise(e, Random.Shared);
                return new LessonExerciseDto(e.Id, new QuestionDto(i, q.Format, q.Source, q.Prompt, q.Hint, q.Options, q.ExerciseType, q.Direction, q.ImageUrl, q.ImageCredit));
            })
            .ToList();
    }
}
