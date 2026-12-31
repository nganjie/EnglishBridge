using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ContentImportService(EnglishBridgeDataContext db, ICurrentUserService currentUser) : IContentImportService
{
    public async Task<ApiResponse<ImportReport>> ImportAsync(ImportDocument document, bool dryRun, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);

        var errors = Validate(document);
        if (errors.Count > 0)
        {
            return ApiResponse<ImportReport>.Fail(
                ContentErrorCodes.ImportInvalid,
                data: new ImportReport(dryRun, new ImportCounts(0, 0, 0, 0), [], errors));
        }

        var plan = await ImportPlan.LoadAsync(db, ct);
        var (status, source) = ContentAuthorship.For(currentUser);
        var skipped = new List<ImportSkipped>();
        int domains = 0, themes = 0, items = 0, lessons = 0, exercises = 0, resources = 0;
        var unresolved = new List<ImportError>();

        for (var d = 0; d < document.Domains!.Count; d++)
        {
            var domainInput = document.Domains[d];
            var domain = plan.FindDomain(domainInput.Name!);
            if (domain is null)
            {
                domain = plan.AddDomain(domainInput.Name!.Trim());
                db.Domains.Add(domain);
                domains++;
            }

            var themeInputs = domainInput.Themes ?? [];
            for (var t = 0; t < themeInputs.Count; t++)
            {
                var themeInput = themeInputs[t];
                var theme = plan.FindTheme(domain.Id, themeInput.Name!);
                if (theme is null)
                {
                    theme = plan.AddTheme(domain.Id, themeInput.Name!.Trim(), RequestValidation.CleanOptional(themeInput.Description));
                    db.Themes.Add(theme);
                    themes++;
                }

                var path = $"domains[{d}].themes[{t}]";
                var itemInputs = themeInput.Items ?? [];
                for (var i = 0; i < itemInputs.Count; i++)
                {
                    var input = itemInputs[i];
                    if (!plan.TryClaimItem(theme.Id, input.English!, input.Type!.Value))
                    {
                        skipped.Add(new ImportSkipped($"{path}.items[{i}]", ContentErrorCodes.Duplicate, input.English!.Trim()));
                        continue;
                    }

                    var item = new Item
                    {
                        ThemeId = theme.Id,
                        Level = input.Level!.Value,
                        Type = input.Type.Value,
                        English = input.English!.Trim(),
                        French = input.French!.Trim(),
                        Phonetic = RequestValidation.CleanOptional(input.Phonetic),
                        Notes = RequestValidation.CleanOptional(input.Notes),
                        Examples = RequestValidation.Clean(input.Examples),
                        HumanAudioUrl = RequestValidation.CleanOptional(input.HumanAudioUrl),
                        PronunciationCheckNeeded = input.PronunciationCheckNeeded,
                        ImageUrl = RequestValidation.CleanOptional(input.ImageUrl),
                        ImageCredit = RequestValidation.CleanOptional(input.ImageUrl) is null ? null : RequestValidation.CleanOptional(input.ImageCredit),
                        Status = status,
                        Source = source,
                    };
                    db.Items.Add(item);
                    plan.RecordItem(theme.Id, item.English, item.Id);
                    items++;
                }

                var lessonInputs = themeInput.Lessons ?? [];
                for (var l = 0; l < lessonInputs.Count; l++)
                {
                    var input = lessonInputs[l];
                    if (!plan.TryClaimLesson(theme.Id, input.Level!.Value, input.Title!))
                    {
                        skipped.Add(new ImportSkipped($"{path}.lessons[{l}]", ContentErrorCodes.NameTaken, input.Title!.Trim()));
                        continue;
                    }

                    var lesson = new Lesson
                    {
                        ThemeId = theme.Id,
                        Level = input.Level.Value,
                        Title = input.Title!.Trim(),
                        SummaryEn = input.SummaryEn!.Trim(),
                        SummaryFr = input.SummaryFr!.Trim(),
                        ExplanationEn = input.ExplanationEn!.Trim(),
                        ExplanationFr = input.ExplanationFr!.Trim(),
                        Examples = RequestValidation.Clean(input.Examples),
                        Pitfalls = RequestValidation.Clean(input.Pitfalls),
                        ImageUrl = RequestValidation.CleanImage(input.ImageUrl, input.ImageCredit).Url,
                        ImageCredit = RequestValidation.CleanImage(input.ImageUrl, input.ImageCredit).Credit,
                        Status = status,
                        Source = source,
                    };
                    db.Lessons.Add(lesson);
                    plan.RecordLesson(theme.Id, lesson.Level, lesson.Title, lesson.Id);
                    lessons++;
                }

                var exerciseInputs = themeInput.Exercises ?? [];
                for (var x = 0; x < exerciseInputs.Count; x++)
                {
                    var input = exerciseInputs[x];
                    var exercisePath = $"{path}.exercises[{x}]";
                    if (!plan.TryClaimExercise(theme.Id, input.Level!.Value, input.Type!.Value, input.Prompt!))
                    {
                        skipped.Add(new ImportSkipped(exercisePath, ContentErrorCodes.NameTaken, input.Prompt!.Trim()));
                        continue;
                    }

                    var itemIds = new List<Guid>();
                    var itemTexts = input.Items ?? [];
                    for (var k = 0; k < itemTexts.Count; k++)
                    {
                        if (plan.FindItem(theme.Id, itemTexts[k]) is { } itemId)
                        {
                            itemIds.Add(itemId);
                        }
                        else
                        {
                            unresolved.Add(new ImportError($"{exercisePath}.items[{k}]", FieldErrorCodes.Invalid));
                        }
                    }

                    Guid? lessonId = null;
                    if (!string.IsNullOrWhiteSpace(input.Lesson))
                    {
                        lessonId = plan.FindLesson(theme.Id, input.Level.Value, input.Lesson);
                        if (lessonId is null)
                        {
                            unresolved.Add(new ImportError($"{exercisePath}.lesson", FieldErrorCodes.Invalid));
                        }
                    }

                    db.Exercises.Add(new Exercise
                    {
                        ThemeId = theme.Id,
                        Level = input.Level.Value,
                        Type = input.Type.Value,
                        Direction = input.Type == ExerciseType.Translation ? input.Direction : null,
                        Prompt = input.Prompt!.Trim(),
                        PromptTranslation = RequestValidation.CleanOptional(input.PromptTranslation),
                        Choices = Trimmed(input.Choices),
                        Answers = Trimmed(input.Answers),
                        Explanation = RequestValidation.CleanOptional(input.Explanation),
                        ItemIds = [.. itemIds.Distinct()],
                        LessonId = lessonId,
                        ImageUrl = RequestValidation.CleanImage(input.ImageUrl, input.ImageCredit).Url,
                        ImageCredit = RequestValidation.CleanImage(input.ImageUrl, input.ImageCredit).Credit,
                        Status = status,
                        Source = source,
                    });
                    exercises++;
                }

                var resourceInputs = themeInput.Resources ?? [];
                for (var r = 0; r < resourceInputs.Count; r++)
                {
                    var input = resourceInputs[r];
                    if (!plan.TryClaimResource(theme.Id, input.Level!.Value, input.Title!))
                    {
                        skipped.Add(new ImportSkipped($"{path}.resources[{r}]", ContentErrorCodes.NameTaken, input.Title!.Trim()));
                        continue;
                    }

                    db.ImmersionResources.Add(new ImmersionResource
                    {
                        ThemeId = theme.Id,
                        Level = input.Level.Value,
                        Kind = input.Kind!.Value,
                        Title = input.Title!.Trim(),
                        Url = RequestValidation.CleanOptional(input.Url),
                        SourceName = RequestValidation.CleanOptional(input.SourceName),
                        Summary = input.Summary!.Trim(),
                        Text = string.IsNullOrWhiteSpace(input.Text) ? null : input.Text.Trim(),
                        DurationMinutes = input.DurationMinutes,
                        Status = status,
                        Source = source,
                    });
                    resources++;
                }
            }
        }

        if (unresolved.Count > 0)
        {
            db.ChangeTracker.Clear();
            return ApiResponse<ImportReport>.Fail(
                ContentErrorCodes.ImportInvalid,
                data: new ImportReport(dryRun, new ImportCounts(0, 0, 0, 0), [], unresolved));
        }

        var report = new ImportReport(dryRun, new ImportCounts(domains, themes, items, lessons, exercises, resources), skipped, []);
        if (dryRun)
        {
            db.ChangeTracker.Clear();
            return ApiResponse<ImportReport>.Ok(report);
        }

        // Un seul enregistrement : tout le document est écrit, ou rien.
        return await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.Saved => ApiResponse<ImportReport>.Ok(report),
            ContentWrites.Outcome.UniqueViolation => ApiResponse<ImportReport>.Fail(ContentErrorCodes.Duplicate),
            _ => ApiResponse<ImportReport>.Fail(ContentErrorCodes.ConcurrentUpdate),
        };
    }

    /// <summary>Toutes les erreurs du document, chacune avec son chemin (« domains[0].themes[2].items[5].english »).</summary>
    private static List<ImportError> Validate(ImportDocument document)
    {
        var errors = new List<ImportError>();
        if (document.Domains is not { Count: > 0 })
        {
            errors.Add(new ImportError("domains", FieldErrorCodes.Required));
            return errors;
        }

        for (var d = 0; d < document.Domains.Count; d++)
        {
            var domain = document.Domains[d];
            var domainPath = $"domains[{d}]";
            AddAll(errors, domainPath, new RequestValidation().Required("name", domain?.Name, RequestValidation.NameMaxLength));
            if (domain?.Themes is null)
            {
                continue;
            }

            for (var t = 0; t < domain.Themes.Count; t++)
            {
                var theme = domain.Themes[t];
                var themePath = $"{domainPath}.themes[{t}]";
                AddAll(errors, themePath, new RequestValidation()
                    .Required("name", theme?.Name, RequestValidation.NameMaxLength)
                    .Optional("description", theme?.Description, RequestValidation.TextMaxLength));
                if (theme is null)
                {
                    continue;
                }

                for (var i = 0; i < (theme.Items?.Count ?? 0); i++)
                {
                    var item = theme.Items![i];
                    var itemPath = $"{themePath}.items[{i}]";
                    var request = new SaveItemRequest(
                        Guid.Empty,
                        item?.Level,
                        item?.Type,
                        item?.English,
                        item?.French,
                        item?.Phonetic,
                        item?.Notes,
                        item?.Examples,
                        HumanAudioUrl: item?.HumanAudioUrl,
                        ImageUrl: item?.ImageUrl,
                        ImageCredit: item?.ImageCredit);
                    var validation = ItemService.Validate(request, versionRequired: false);
                    if (validation.IsValid && item?.Examples is not { Count: > 0 })
                    {
                        validation.Add("examples", ContentErrorCodes.ExampleRequired);
                    }

                    AddAll(errors, itemPath, validation);
                }

                for (var l = 0; l < (theme.Lessons?.Count ?? 0); l++)
                {
                    var lesson = theme.Lessons![l];
                    var request = new SaveLessonRequest(
                        Guid.Empty,
                        lesson?.Level,
                        lesson?.Title,
                        lesson?.SummaryEn,
                        lesson?.SummaryFr,
                        lesson?.ExplanationEn,
                        lesson?.ExplanationFr,
                        lesson?.Examples,
                        lesson?.Pitfalls,
                        null,
                        lesson?.ImageUrl,
                        lesson?.ImageCredit);
                    AddAll(errors, $"{themePath}.lessons[{l}]", LessonService.Validate(request, versionRequired: false));
                }

                for (var x = 0; x < (theme.Exercises?.Count ?? 0); x++)
                {
                    var exercise = theme.Exercises![x];
                    var request = new SaveExerciseRequest(
                        Guid.Empty,
                        exercise?.Level,
                        exercise?.Type,
                        exercise?.Direction,
                        exercise?.Prompt,
                        exercise?.PromptTranslation,
                        exercise?.Choices,
                        exercise?.Answers,
                        exercise?.Explanation,
                        null,
                        null,
                        null,
                        exercise?.ImageUrl,
                        exercise?.ImageCredit);
                    AddAll(errors, $"{themePath}.exercises[{x}]", ExerciseService.Validate(request, versionRequired: false));
                }

                for (var r = 0; r < (theme.Resources?.Count ?? 0); r++)
                {
                    var resource = theme.Resources![r];
                    var request = new SaveResourceRequest(
                        Guid.Empty,
                        resource?.Level,
                        resource?.Kind,
                        resource?.Title,
                        resource?.Url,
                        resource?.SourceName,
                        resource?.Summary,
                        resource?.Text,
                        resource?.DurationMinutes);
                    AddAll(errors, $"{themePath}.resources[{r}]", ImmersionService.Validate(request, versionRequired: false));
                }
            }
        }

        return errors;
    }

    private static List<string> Trimmed(IReadOnlyList<string>? values)
        => values?.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).ToList() ?? [];

    private static void AddAll(List<ImportError> errors, string path, RequestValidation validation)
        => errors.AddRange(validation.Errors.Select(e => new ImportError($"{path}.{e.Key}", e.Value)));

    /// <summary>
    /// État de la base et du document en cours d'import : ce qui existe déjà et ce que le
    /// document a déjà ajouté, pour détecter aussi les doublons internes au fichier.
    /// </summary>
    private sealed class ImportPlan
    {
        private readonly Dictionary<string, Domain> domains;
        private readonly Dictionary<(Guid DomainId, string Name), Theme> themes;
        private readonly HashSet<(Guid ThemeId, string Normalized, ItemType Type)> items;
        private readonly HashSet<(Guid ThemeId, CefrLevel Level, string Title)> lessons;
        private readonly HashSet<(Guid ThemeId, CefrLevel Level, ExerciseType Type, string Prompt)> exercises;
        private readonly HashSet<(Guid ThemeId, CefrLevel Level, string Title)> resources;
        private readonly Dictionary<(Guid ThemeId, string Normalized), Guid> itemIds;
        private readonly Dictionary<(Guid ThemeId, CefrLevel Level, string Title), Guid> lessonIds;
        private readonly Dictionary<Guid, int> nextThemePosition;
        private int nextDomainPosition;

        private ImportPlan(
            List<Domain> existingDomains,
            List<Theme> existingThemes,
            List<(Guid ThemeId, string Normalized, ItemType Type, Guid Id)> existingItems,
            List<(Guid ThemeId, CefrLevel Level, string Title, Guid Id)> existingLessons,
            IEnumerable<(Guid, CefrLevel, ExerciseType, string)> existingExercises,
            IEnumerable<(Guid, CefrLevel, string)> existingResources)
        {
            domains = existingDomains.ToDictionary(d => Key(d.Name));
            themes = existingThemes.ToDictionary(t => (t.DomainId, Key(t.Name)));
            items = [.. existingItems.Select(i => (i.ThemeId, i.Normalized, i.Type))];
            lessons = [.. existingLessons.Select(l => (l.ThemeId, l.Level, l.Title))];
            exercises = [.. existingExercises];
            resources = [.. existingResources];
            itemIds = existingItems.GroupBy(i => (i.ThemeId, i.Normalized)).ToDictionary(g => g.Key, g => g.First().Id);
            lessonIds = existingLessons.ToDictionary(l => (l.ThemeId, l.Level, l.Title), l => l.Id);
            nextDomainPosition = existingDomains.Count == 0 ? 0 : existingDomains.Max(d => d.Position) + 1;
            nextThemePosition = existingThemes.GroupBy(t => t.DomainId).ToDictionary(g => g.Key, g => g.Max(t => t.Position) + 1);
        }

        public static async Task<ImportPlan> LoadAsync(EnglishBridgeDataContext db, CancellationToken ct)
        {
            var existingDomains = await db.Domains.ToListAsync(ct);
            var existingThemes = await db.Themes.ToListAsync(ct);
            var existingItems = await db.Items.Select(i => new { i.ThemeId, i.NormalizedEnglish, i.Type, i.Id }).ToListAsync(ct);
            var existingLessons = await db.Lessons.Select(l => new { l.ThemeId, l.Level, l.Title, l.Id }).ToListAsync(ct);
            var existingExercises = await db.Exercises.Select(e => new { e.ThemeId, e.Level, e.Type, e.Prompt }).ToListAsync(ct);
            var existingResources = await db.ImmersionResources.Select(r => new { r.ThemeId, r.Level, r.Title }).ToListAsync(ct);

            return new ImportPlan(
                existingDomains,
                existingThemes,
                [.. existingItems.Select(i => (i.ThemeId, i.NormalizedEnglish, i.Type, i.Id))],
                [.. existingLessons.Select(l => (l.ThemeId, l.Level, Key(l.Title), l.Id))],
                existingExercises.Select(e => (e.ThemeId, e.Level, e.Type, Key(e.Prompt))),
                existingResources.Select(r => (r.ThemeId, r.Level, Key(r.Title))));
        }

        public Domain? FindDomain(string name) => domains.GetValueOrDefault(Key(name));

        public Domain AddDomain(string name)
        {
            var domain = new Domain { Name = name, Position = nextDomainPosition++ };
            domains[Key(name)] = domain;
            return domain;
        }

        public Theme? FindTheme(Guid domainId, string name) => themes.GetValueOrDefault((domainId, Key(name)));

        public Theme AddTheme(Guid domainId, string name, string? description)
        {
            var position = nextThemePosition.GetValueOrDefault(domainId);
            nextThemePosition[domainId] = position + 1;
            var theme = new Theme { DomainId = domainId, Name = name, Description = description, Position = position };
            themes[(domainId, Key(name))] = theme;
            return theme;
        }

        /// <summary>Faux si l'élément existe déjà dans ce thème (en base ou plus haut dans le document).</summary>
        public bool TryClaimItem(Guid themeId, string english, ItemType type)
            => items.Add((themeId, TextNormalization.Normalize(english), type));

        public bool TryClaimLesson(Guid themeId, CefrLevel level, string title)
            => lessons.Add((themeId, level, Key(title)));

        public bool TryClaimExercise(Guid themeId, CefrLevel level, ExerciseType type, string prompt)
            => exercises.Add((themeId, level, type, Key(prompt)));

        public bool TryClaimResource(Guid themeId, CefrLevel level, string title)
            => resources.Add((themeId, level, Key(title)));

        public void RecordItem(Guid themeId, string english, Guid id)
            => itemIds.TryAdd((themeId, TextNormalization.Normalize(english)), id);

        public void RecordLesson(Guid themeId, CefrLevel level, string title, Guid id)
            => lessonIds.TryAdd((themeId, level, Key(title)), id);

        public Guid? FindItem(Guid themeId, string english)
            => itemIds.TryGetValue((themeId, TextNormalization.Normalize(english)), out var id) ? id : null;

        public Guid? FindLesson(Guid themeId, CefrLevel level, string title)
            => lessonIds.TryGetValue((themeId, level, Key(title)), out var id) ? id : null;

        private static string Key(string name) => name.Trim().ToUpperInvariant();
    }
}
