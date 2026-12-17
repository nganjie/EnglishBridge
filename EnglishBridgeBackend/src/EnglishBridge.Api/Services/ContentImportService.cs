using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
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
        int domains = 0, themes = 0, items = 0, lessons = 0;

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

                    db.Items.Add(new Item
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
                        Status = status,
                        Source = source,
                    });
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

                    db.Lessons.Add(new Lesson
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
                        Status = status,
                        Source = source,
                    });
                    lessons++;
                }
            }
        }

        var report = new ImportReport(dryRun, new ImportCounts(domains, themes, items, lessons), skipped, []);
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
                        HumanAudioUrl: item?.HumanAudioUrl);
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
                        lesson?.Pitfalls);
                    AddAll(errors, $"{themePath}.lessons[{l}]", LessonService.Validate(request, versionRequired: false));
                }
            }
        }

        return errors;
    }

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
        private readonly Dictionary<Guid, int> nextThemePosition;
        private int nextDomainPosition;

        private ImportPlan(
            List<Domain> existingDomains,
            List<Theme> existingThemes,
            IEnumerable<(Guid, string, ItemType)> existingItems,
            IEnumerable<(Guid, CefrLevel, string)> existingLessons)
        {
            domains = existingDomains.ToDictionary(d => Key(d.Name));
            themes = existingThemes.ToDictionary(t => (t.DomainId, Key(t.Name)));
            items = [.. existingItems];
            lessons = [.. existingLessons];
            nextDomainPosition = existingDomains.Count == 0 ? 0 : existingDomains.Max(d => d.Position) + 1;
            nextThemePosition = existingThemes.GroupBy(t => t.DomainId).ToDictionary(g => g.Key, g => g.Max(t => t.Position) + 1);
        }

        public static async Task<ImportPlan> LoadAsync(EnglishBridgeDataContext db, CancellationToken ct)
        {
            var existingDomains = await db.Domains.ToListAsync(ct);
            var existingThemes = await db.Themes.ToListAsync(ct);
            var existingItems = await db.Items.Select(i => new { i.ThemeId, i.NormalizedEnglish, i.Type }).ToListAsync(ct);
            var existingLessons = await db.Lessons.Select(l => new { l.ThemeId, l.Level, l.Title }).ToListAsync(ct);

            return new ImportPlan(
                existingDomains,
                existingThemes,
                existingItems.Select(i => (i.ThemeId, i.NormalizedEnglish, i.Type)),
                existingLessons.Select(l => (l.ThemeId, l.Level, Key(l.Title))));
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

        private static string Key(string name) => name.Trim().ToUpperInvariant();
    }
}
