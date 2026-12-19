using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Export;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>Export du contenu (format de l'import) et des données d'un apprenant (spec export).</summary>
public sealed class ExportService(EnglishBridgeDataContext db, ICurrentUserService user, TimeProvider clock) : IExportService
{
    public async Task<ApiResponse<ImportDocument>> ExportContentAsync(CancellationToken ct)
    {
        var domains = await db.Domains.AsNoTracking().OrderBy(d => d.Position).ThenBy(d => d.Name).ToListAsync(ct);
        var themes = await db.Themes.AsNoTracking().OrderBy(t => t.Position).ThenBy(t => t.Name).ToListAsync(ct);
        var items = await db.Items.AsNoTracking().Where(i => i.Status == ContentStatus.Validated)
            .OrderBy(i => i.Level).ThenBy(i => i.English).ToListAsync(ct);
        var lessons = await db.Lessons.AsNoTracking().Where(l => l.Status == ContentStatus.Validated)
            .OrderBy(l => l.Level).ThenBy(l => l.Title).ToListAsync(ct);
        var exercises = await db.Exercises.AsNoTracking().Where(e => e.Status == ContentStatus.Validated)
            .OrderBy(e => e.Level).ThenBy(e => e.CreatedAt).ToListAsync(ct);
        var resources = await db.ImmersionResources.AsNoTracking().Where(r => r.Status == ContentStatus.Validated)
            .OrderBy(r => r.Level).ThenBy(r => r.Title).ToListAsync(ct);

        var itemTexts = items.ToDictionary(i => i.Id, i => i.English);
        var lessonTitles = lessons.ToDictionary(l => l.Id, l => l.Title);

        var document = new ImportDocument(domains.Select(d => new ImportDomain(
            d.Name,
            themes.Where(t => t.DomainId == d.Id).Select(t => new ImportTheme(
                t.Name,
                t.Description,
                items.Where(i => i.ThemeId == t.Id).Select(i => new ImportItem(
                    i.Level, i.Type, i.English, i.French, i.Phonetic, i.Notes, i.Examples,
                    i.HumanAudioUrl, i.PronunciationCheckNeeded, i.ImageUrl, i.ImageCredit)).ToList(),
                lessons.Where(l => l.ThemeId == t.Id).Select(l => new ImportLesson(
                    l.Level, l.Title, l.SummaryEn, l.SummaryFr, l.ExplanationEn, l.ExplanationFr, l.Examples, l.Pitfalls)).ToList(),
                exercises.Where(e => e.ThemeId == t.Id).Select(e => new ImportExercise(
                    e.Level, e.Type, e.Direction, e.Prompt, e.PromptTranslation, e.Choices, e.Answers, e.Explanation,
                    // Un exercice ne garde que les liens vers du contenu exporté, pour que l'import le relise.
                    e.ItemIds.Where(itemTexts.ContainsKey).Select(id => itemTexts[id]).ToList(),
                    e.LessonId is { } lessonId ? lessonTitles.GetValueOrDefault(lessonId) : null)).ToList(),
                resources.Where(r => r.ThemeId == t.Id).Select(r => new ImportResource(
                    r.Level, r.Kind, r.Title, r.Url, r.SourceName, r.Summary, r.Text, r.DurationMinutes)).ToList())).ToList())).ToList());

        return ApiResponse<ImportDocument>.Ok(document);
    }

    public async Task<ApiResponse<LearnerExport>> ExportLearnerAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<LearnerExport>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var account = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (account is null)
        {
            return ApiResponse<LearnerExport>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var cards = await db.ReviewCards.AsNoTracking().Where(c => c.UserId == userId)
            .OrderBy(c => c.Item!.English).ThenBy(c => c.Skill)
            .Select(c => new ExportedCard(
                c.Item!.English, c.Item.French, c.Item.Theme!.Name, c.Item.Level, c.Skill, c.State, c.Due, c.LastReview, c.Reps, c.Lapses))
            .ToListAsync(ct);
        var themeNames = await db.Themes.AsNoTracking().IgnoreQueryFilters().ToDictionaryAsync(t => t.Id, t => t.Name, ct);
        var tests = (await db.TestResults.AsNoTracking().Where(t => t.UserId == userId).OrderBy(t => t.StartedAt).ToListAsync(ct))
            .Select(t => new ExportedTest(
                t.Kind, t.ThemeId is { } id ? themeNames.GetValueOrDefault(id) : null, t.Level, t.Score, t.Passed, t.StartedAt, t.CompletedAt))
            .ToList();
        var writings = await db.Writings.AsNoTracking().Where(w => w.UserId == userId).OrderBy(w => w.CreatedAt)
            .Select(w => new ExportedWriting(w.Topic, w.Text, w.WordCount, w.Correction, w.CreatedAt))
            .ToListAsync(ct);
        var conversations = await db.Conversations.AsNoTracking().Where(c => c.UserId == userId).OrderBy(c => c.StartedAt)
            .Select(c => new ExportedConversation(c.ScenarioId, c.Level, c.StartedAt, c.Ended, c.Messages))
            .ToListAsync(ct);
        var mistakes = await db.LearnerMistakes.AsNoTracking().Where(m => m.UserId == userId).OrderByDescending(m => m.Occurrences)
            .Select(m => new ExportedMistake(m.Original, m.Correction, m.Explanation, m.Category, m.Source, m.Occurrences, m.LastSeenAt))
            .ToListAsync(ct);
        var words = await db.SavedWords.AsNoTracking().Where(w => w.UserId == userId).OrderBy(w => w.CreatedAt)
            .Select(w => new ExportedSavedWord(
                w.Word, w.Sentence, db.Items.Where(i => i.Id == w.ItemId).Select(i => i.English).FirstOrDefault(), w.CreatedAt))
            .ToListAsync(ct);

        return ApiResponse<LearnerExport>.Ok(new LearnerExport(
            clock.GetUtcNow(),
            new ExportedProfile(account.Email ?? string.Empty, account.DisplayName, account.StartingLevel, account.CreatedAt),
            cards, tests, writings, conversations, mistakes, words));
    }
}
