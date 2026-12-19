using System.Linq.Expressions;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

/// <summary>Ressources d'immersion (spec immersion, IM1 à IM4) et mots gardés par l'apprenant (IM5 à IM7).</summary>
public sealed class ImmersionService(EnglishBridgeDataContext db, ICurrentUserService user, TimeProvider clock) : IImmersionService
{
    public const int TitleMaxLength = 200;
    public const int SourceNameMaxLength = 100;
    public const int ResourceTextMaxLength = 6000;
    public const int MaxDurationMinutes = 600;
    public const int WordMaxLength = 60;
    public const int DefaultFrequentLimit = 50;
    public const int MaxFrequentLimit = 100;

    private static readonly Expression<Func<ImmersionResource, ResourceDto>> ToDto = r => new ResourceDto(
        r.Id, r.ThemeId, r.Theme!.Name, r.Level, r.Kind, r.Title, r.Url, r.SourceName, r.Summary, r.Text,
        r.DurationMinutes, r.Status, r.Source, r.Version, r.UpdatedAt);

    private IQueryable<ImmersionResource> Visible => db.ImmersionResources.AsNoTracking()
        .Where(r => r.Status == ContentStatus.Validated && r.Theme!.IsActive && r.Theme.Domain!.IsActive);

    public async Task<ApiResponse<IReadOnlyList<ResourceSummaryDto>>> ListVisibleAsync(CefrLevel? level, Guid? themeId, CancellationToken ct)
    {
        var resources = Visible;
        if (level is { } l)
        {
            resources = resources.Where(r => r.Level == l);
        }

        if (themeId is { } t)
        {
            resources = resources.Where(r => r.ThemeId == t);
        }

        IReadOnlyList<ResourceSummaryDto> result = await resources
            .OrderBy(r => r.Level).ThenBy(r => r.Theme!.Name).ThenBy(r => r.Title)
            .Select(r => new ResourceSummaryDto(
                r.Id, r.ThemeId, r.Theme!.Name, r.Level, r.Kind, r.Title, r.SourceName, r.Summary, r.DurationMinutes, r.Text != null))
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<ResourceSummaryDto>>.Ok(result);
    }

    public async Task<ApiResponse<ResourceDto>> GetVisibleAsync(Guid id, CancellationToken ct)
    {
        var resource = await Visible.Where(r => r.Id == id).Select(ToDto).FirstOrDefaultAsync(ct);
        return resource is null ? ApiResponse<ResourceDto>.Fail(ImmersionErrorCodes.NotFound) : ApiResponse<ResourceDto>.Ok(resource);
    }

    public async Task<ApiResponse<IReadOnlyList<ResourceDto>>> ListAsync(ResourceQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var resources = db.ImmersionResources.AsNoTracking();
        if (query.ThemeId is { } t)
        {
            resources = resources.Where(r => r.ThemeId == t);
        }

        if (query.Level is { } l)
        {
            resources = resources.Where(r => r.Level == l);
        }

        if (query.Status is { } s)
        {
            resources = resources.Where(r => r.Status == s);
        }

        IReadOnlyList<ResourceDto> result = await resources
            .OrderBy(r => r.Level).ThenBy(r => r.Title)
            .Select(ToDto)
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<ResourceDto>>.Ok(result);
    }

    public async Task<ApiResponse<ResourceDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var resource = await db.ImmersionResources.AsNoTracking().Where(r => r.Id == id).Select(ToDto).FirstOrDefaultAsync(ct);
        return resource is null ? ApiResponse<ResourceDto>.Fail(ImmersionErrorCodes.NotFound) : ApiResponse<ResourceDto>.Ok(resource);
    }

    public async Task<ApiResponse<ResourceDto>> CreateAsync(SaveResourceRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var refusal = await CheckAsync(request, null, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        var (status, source) = ContentAuthorship.For(user);
        var resource = new ImmersionResource
        {
            ThemeId = request.ThemeId,
            Title = string.Empty,
            Summary = string.Empty,
            Status = status,
            Source = source,
        };
        Apply(resource, request);
        db.ImmersionResources.Add(resource);
        return await SaveAndReturnAsync(resource.Id, ct);
    }

    public async Task<ApiResponse<ResourceDto>> UpdateAsync(Guid id, SaveResourceRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var resource = await db.ImmersionResources.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (resource is null)
        {
            return ApiResponse<ResourceDto>.Fail(ImmersionErrorCodes.NotFound);
        }

        var refusal = await CheckAsync(request, id, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        db.ExpectVersion(resource, request.Version!.Value);
        resource.ThemeId = request.ThemeId;
        Apply(resource, request);
        resource.Status = ContentAuthorship.AfterUpdate(user, resource.Status);
        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var resource = await db.ImmersionResources.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (resource is null)
        {
            return ApiResponse.Fail(ImmersionErrorCodes.NotFound);
        }

        db.ImmersionResources.Remove(resource);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<IReadOnlyList<SavedWordDto>>> ListWordsAsync(CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<IReadOnlyList<SavedWordDto>>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var pending = await db.SavedWords.Where(w => w.UserId == userId && w.ItemId == null).ToListAsync(ct);
        if (pending.Count > 0)
        {
            var matches = await MatchAsync(pending.Select(w => w.NormalizedWord), ct);
            var now = clock.GetUtcNow();
            var linked = false;
            foreach (var word in pending)
            {
                if (matches.TryGetValue(word.NormalizedWord, out var itemId))
                {
                    word.ItemId = itemId;
                    await IntroduceAsync(userId, itemId, now, ct);
                    linked = true;
                }
            }

            if (linked)
            {
                await SaveIgnoringRacesAsync(ct);
            }
        }

        return ApiResponse<IReadOnlyList<SavedWordDto>>.Ok(await ProjectAsync(db.SavedWords.Where(w => w.UserId == userId), ct));
    }

    public async Task<ApiResponse<SavedWordDto>> SaveWordAsync(SaveWordRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (user.ActorId is not { } userId)
        {
            return ApiResponse<SavedWordDto>.Fail(AuthErrorCodes.Unauthenticated);
        }

        var normalized = TextNormalization.Normalize(request.Word);
        var validation = new RequestValidation()
            .Required("word", request.Word, WordMaxLength)
            .Required("sentence", request.Sentence, RequestValidation.TextMaxLength);
        if (validation.IsValid && normalized.Length == 0)
        {
            validation.Add("word", FieldErrorCodes.Invalid);
        }

        if (!validation.IsValid)
        {
            return validation.ToFailure<SavedWordDto>();
        }

        if (request.ResourceId is { } resourceId && !await Visible.AnyAsync(r => r.Id == resourceId, ct))
        {
            return ApiResponse<SavedWordDto>.Fail(ImmersionErrorCodes.NotFound);
        }

        var existing = await db.SavedWords.FirstOrDefaultAsync(w => w.UserId == userId && w.NormalizedWord == normalized, ct);
        if (existing is null)
        {
            var now = clock.GetUtcNow();
            var matches = await MatchAsync([normalized], ct);
            var itemId = matches.TryGetValue(normalized, out var found) ? found : (Guid?)null;
            db.SavedWords.Add(new SavedWord
            {
                UserId = userId,
                Word = RequestValidation.Clean(request.Word!),
                NormalizedWord = normalized,
                Sentence = RequestValidation.Clean(request.Sentence!),
                ResourceId = request.ResourceId,
                ItemId = itemId,
                CreatedAt = now,
            });
            if (itemId is { } id)
            {
                await IntroduceAsync(userId, id, now, ct);
            }

            await SaveIgnoringRacesAsync(ct);
        }

        var saved = await ProjectAsync(db.SavedWords.Where(w => w.UserId == userId && w.NormalizedWord == normalized), ct);
        return ApiResponse<SavedWordDto>.Ok(saved[0]);
    }

    public async Task<ApiResponse> DeleteWordAsync(Guid id, CancellationToken ct)
    {
        if (user.ActorId is not { } userId)
        {
            return ApiResponse.Fail(AuthErrorCodes.Unauthenticated);
        }

        var deleted = await db.SavedWords.Where(w => w.Id == id && w.UserId == userId).ExecuteDeleteAsync(ct);
        return deleted == 0 ? ApiResponse.Fail(ImmersionErrorCodes.WordNotFound) : ApiResponse.Ok();
    }

    public async Task<ApiResponse<IReadOnlyList<FrequentSavedWordDto>>> FrequentWordsAsync(int? limit, CancellationToken ct)
    {
        var take = Math.Clamp(limit ?? DefaultFrequentLimit, 1, MaxFrequentLimit);
        var groups = await db.SavedWords.AsNoTracking()
            .GroupBy(w => w.NormalizedWord)
            .Select(g => new { Word = g.Key, Learners = g.Count(), LastSavedAt = g.Max(w => w.CreatedAt) })
            .OrderByDescending(g => g.Learners)
            .ThenByDescending(g => g.LastSavedAt)
            .Take(take)
            .ToListAsync(ct);
        if (groups.Count == 0)
        {
            return ApiResponse<IReadOnlyList<FrequentSavedWordDto>>.Ok([]);
        }

        var words = groups.Select(g => g.Word).ToList();
        var samples = await db.SavedWords.AsNoTracking()
            .Where(w => words.Contains(w.NormalizedWord))
            .Select(w => new { w.NormalizedWord, w.Word, w.Sentence, w.CreatedAt })
            .ToListAsync(ct);
        var candidates = words.SelectMany(WordForms.Candidates).Distinct().ToList();
        var existing = await db.Items.AsNoTracking()
            .Where(i => candidates.Contains(i.NormalizedEnglish))
            .Select(i => i.NormalizedEnglish)
            .Distinct()
            .ToListAsync(ct);

        IReadOnlyList<FrequentSavedWordDto> result = groups.Select(g =>
        {
            var sample = samples.Where(s => s.NormalizedWord == g.Word).OrderByDescending(s => s.CreatedAt).First();
            var covered = WordForms.Candidates(g.Word).Any(existing.Contains);
            return new FrequentSavedWordDto(sample.Word, sample.Sentence, g.Learners, g.LastSavedAt, covered);
        }).ToList();
        return ApiResponse<IReadOnlyList<FrequentSavedWordDto>>.Ok(result);
    }

    internal static RequestValidation Validate(SaveResourceRequest request, bool versionRequired)
    {
        var validation = new RequestValidation()
            .Defined("level", request.Level)
            .Defined("kind", request.Kind)
            .Required("title", request.Title, TitleMaxLength)
            .Required("summary", request.Summary, RequestValidation.TextMaxLength)
            .Optional("source_name", request.SourceName, SourceNameMaxLength);

        var reading = request.Kind == ResourceKind.Reading;
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            if (!reading)
            {
                validation.Add("url", FieldErrorCodes.Required);
            }
        }
        else if (!IsHttps(request.Url))
        {
            validation.Add("url", FieldErrorCodes.Invalid);
        }

        if (reading)
        {
            validation.Required("text", request.Text, ResourceTextMaxLength);
        }
        else
        {
            validation.Optional("text", request.Text, ResourceTextMaxLength);
        }

        if (request.DurationMinutes is { } minutes && (minutes < 1 || minutes > MaxDurationMinutes))
        {
            validation.Add("duration_minutes", FieldErrorCodes.Invalid);
        }

        return versionRequired ? validation.Present("version", request.Version) : validation;
    }

    private static bool IsHttps(string url)
    {
        var trimmed = url.Trim();
        return trimmed.Length <= RequestValidation.TextMaxLength
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps;
    }

    private async Task<ApiResponse<ResourceDto>?> CheckAsync(SaveResourceRequest request, Guid? exceptId, CancellationToken ct)
    {
        var validation = Validate(request, exceptId is not null);
        if (!validation.IsValid)
        {
            return validation.ToFailure<ResourceDto>();
        }

        if (!await db.Themes.AnyAsync(t => t.Id == request.ThemeId, ct))
        {
            return ApiResponse<ResourceDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var pattern = TextMatching.Literal(request.Title!.Trim());
        var taken = await db.ImmersionResources.AnyAsync(
            r => r.ThemeId == request.ThemeId && r.Level == request.Level && r.Id != exceptId
                 && EF.Functions.ILike(r.Title, pattern, TextMatching.EscapeCharacter),
            ct);
        return taken ? ApiResponse<ResourceDto>.Fail(ContentErrorCodes.NameTaken) : null;
    }

    private static void Apply(ImmersionResource resource, SaveResourceRequest request)
    {
        resource.Level = request.Level!.Value;
        resource.Kind = request.Kind!.Value;
        resource.Title = RequestValidation.Clean(request.Title!);
        resource.Summary = RequestValidation.Clean(request.Summary!);
        resource.Url = string.IsNullOrWhiteSpace(request.Url) ? null : request.Url.Trim();
        resource.SourceName = RequestValidation.CleanOptional(request.SourceName);
        resource.Text = string.IsNullOrWhiteSpace(request.Text) ? null : request.Text.Trim();
        resource.DurationMinutes = request.DurationMinutes;
    }

    private async Task<ApiResponse<ResourceDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
        => await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.ConcurrentUpdate => ApiResponse<ResourceDto>.Fail(ContentErrorCodes.ConcurrentUpdate),
            ContentWrites.Outcome.UniqueViolation => ApiResponse<ResourceDto>.Fail(ContentErrorCodes.NameTaken),
            _ => await GetAsync(id, ct),
        };

    /// <summary>Élément visible de l'apprenant pour chaque mot : la forme exacte d'abord, puis les formes simples.</summary>
    private async Task<Dictionary<string, Guid>> MatchAsync(IEnumerable<string> words, CancellationToken ct)
    {
        var forms = words.Distinct().ToDictionary(w => w, WordForms.Candidates);
        var all = forms.Values.SelectMany(f => f).Distinct().ToList();
        var items = await db.Items.AsNoTracking()
            .Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive)
            .Where(i => all.Contains(i.NormalizedEnglish))
            .OrderBy(i => i.Level).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.NormalizedEnglish })
            .ToListAsync(ct);

        var result = new Dictionary<string, Guid>();
        foreach (var (word, candidates) in forms)
        {
            var match = candidates.Select(c => items.FirstOrDefault(i => i.NormalizedEnglish == c)).FirstOrDefault(i => i is not null);
            if (match is not null)
            {
                result[word] = match.Id;
            }
        }

        return result;
    }

    private async Task IntroduceAsync(Guid userId, Guid itemId, DateTimeOffset now, CancellationToken ct)
    {
        var tracked = db.ReviewCards.Local.Any(c => c.UserId == userId && c.ItemId == itemId);
        if (!tracked && !await db.ReviewCards.AnyAsync(c => c.UserId == userId && c.ItemId == itemId, ct))
        {
            db.ReviewCards.AddRange(CardReviews.Introduce(userId, itemId, now));
        }
    }

    /// <summary>Deux onglets qui gardent le même mot en même temps : le second ne change rien.</summary>
    private async Task SaveIgnoringRacesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
        }
    }

    private async Task<IReadOnlyList<SavedWordDto>> ProjectAsync(IQueryable<SavedWord> words, CancellationToken ct)
        => await words.AsNoTracking()
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new SavedWordDto(
                w.Id,
                w.Word,
                w.Sentence,
                w.ResourceId,
                db.ImmersionResources.Where(r => r.Id == w.ResourceId).Select(r => r.Title).FirstOrDefault(),
                w.ItemId,
                db.Items.Where(i => i.Id == w.ItemId).Select(i => i.English).FirstOrDefault(),
                db.Items.Where(i => i.Id == w.ItemId).Select(i => i.French).FirstOrDefault(),
                w.CreatedAt))
            .ToListAsync(ct);
}
