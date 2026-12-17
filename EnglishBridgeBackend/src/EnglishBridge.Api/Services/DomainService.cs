using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class DomainService(EnglishBridgeDataContext db) : IDomainService
{
    public async Task<ApiResponse<IReadOnlyList<CatalogDomainDto>>> GetCatalogAsync(CancellationToken ct)
    {
        var domains = await db.Domains
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Position)
            .Select(d => new
            {
                d.Id,
                d.Name,
                Themes = d.Themes.Where(t => t.IsActive).OrderBy(t => t.Position).Select(t => new { t.Id, t.Name, t.Description }).ToList(),
            })
            .ToListAsync(ct);

        var counts = await db.Items
            .AsNoTracking()
            .Where(i => i.Status == ContentStatus.Validated && i.Theme!.IsActive && i.Theme.Domain!.IsActive)
            .GroupBy(i => new { i.ThemeId, i.Level })
            .Select(g => new { g.Key.ThemeId, g.Key.Level, Count = g.Count() })
            .ToListAsync(ct);
        var countsByTheme = counts.ToLookup(c => c.ThemeId);

        var lessonCounts = await db.Lessons
            .AsNoTracking()
            .Where(l => l.Status == ContentStatus.Validated && l.Theme!.IsActive && l.Theme.Domain!.IsActive)
            .GroupBy(l => new { l.ThemeId, l.Level })
            .Select(g => new { g.Key.ThemeId, g.Key.Level, Count = g.Count() })
            .ToListAsync(ct);
        var lessonCountsByTheme = lessonCounts.ToLookup(c => c.ThemeId);

        IReadOnlyList<CatalogDomainDto> catalog = domains
            .Select(d => new CatalogDomainDto(
                d.Id,
                d.Name,
                d.Themes.Select(t => new CatalogThemeDto(
                    t.Id,
                    t.Name,
                    t.Description,
                    countsByTheme[t.Id].OrderBy(c => c.Level).Select(c => new LevelCountDto(c.Level, c.Count)).ToList(),
                    lessonCountsByTheme[t.Id].OrderBy(c => c.Level).Select(c => new LevelCountDto(c.Level, c.Count)).ToList())).ToList()))
            .ToList();

        return ApiResponse<IReadOnlyList<CatalogDomainDto>>.Ok(catalog);
    }

    public async Task<ApiResponse<IReadOnlyList<DomainTreeDto>>> GetTreeAsync(CancellationToken ct)
    {
        IReadOnlyList<DomainTreeDto> tree = await QueryTree(db.Domains).ToListAsync(ct);
        return ApiResponse<IReadOnlyList<DomainTreeDto>>.Ok(tree);
    }

    public async Task<ApiResponse<DomainTreeDto>> CreateAsync(CreateDomainRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = new RequestValidation().Required("name", request.Name, RequestValidation.NameMaxLength);
        if (!validation.IsValid)
        {
            return validation.ToFailure<DomainTreeDto>();
        }

        var name = RequestValidation.Clean(request.Name!);
        if (await IsNameTakenAsync(name, null, ct))
        {
            return ApiResponse<DomainTreeDto>.Fail(ContentErrorCodes.NameTaken);
        }

        var position = await db.Domains.Select(d => (int?)d.Position).MaxAsync(ct) ?? -1;
        var domain = new Domain { Name = name, Position = position + 1 };
        db.Domains.Add(domain);

        return await SaveAndReturnAsync(domain.Id, ct);
    }

    public async Task<ApiResponse<DomainTreeDto>> UpdateAsync(Guid id, UpdateDomainRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = new RequestValidation().Required("name", request.Name, RequestValidation.NameMaxLength);
        if (!validation.IsValid)
        {
            return validation.ToFailure<DomainTreeDto>();
        }

        var domain = await db.Domains.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (domain is null)
        {
            return ApiResponse<DomainTreeDto>.Fail(ContentErrorCodes.NotFound);
        }

        var name = RequestValidation.Clean(request.Name!);
        if (await IsNameTakenAsync(name, id, ct))
        {
            return ApiResponse<DomainTreeDto>.Fail(ContentErrorCodes.NameTaken);
        }

        db.ExpectVersion(domain, request.Version);
        domain.Name = name;
        domain.IsActive = request.IsActive;

        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var domain = await db.Domains.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (domain is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        if (await db.Themes.AnyAsync(t => t.DomainId == id, ct))
        {
            return ApiResponse.Fail(ContentErrorCodes.NotEmpty);
        }

        db.Domains.Remove(domain);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse> ReorderAsync(ReorderRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var domains = await db.Domains.ToListAsync(ct);
        if (!Ordering.IsExactPermutation(request.Ids, domains.Select(d => d.Id)))
        {
            return ApiResponse.Fail(ContentErrorCodes.InvalidOrder);
        }

        Ordering.Apply(domains, request.Ids!, (d, position) => d.Position = position);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    private static IQueryable<DomainTreeDto> QueryTree(IQueryable<Domain> domains)
        => domains
            .AsNoTracking()
            .OrderBy(d => d.Position)
            .Select(d => new DomainTreeDto(
                d.Id,
                d.Name,
                d.Position,
                d.IsActive,
                d.Version,
                d.Themes
                    .OrderBy(t => t.Position)
                    .Select(t => new ThemeDto(t.Id, t.DomainId, t.Name, t.Description, t.Position, t.IsActive, t.Version, t.Items.Count, t.Lessons.Count))
                    .ToList()));

    private Task<bool> IsNameTakenAsync(string name, Guid? exceptId, CancellationToken ct)
    {
        var pattern = TextMatching.Literal(name);
        return db.Domains.AnyAsync(d => d.Id != exceptId && EF.Functions.ILike(d.Name, pattern, TextMatching.EscapeCharacter), ct);
    }

    private async Task<ApiResponse<DomainTreeDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
    {
        switch (await db.TrySaveAsync(ct))
        {
            case ContentWrites.Outcome.ConcurrentUpdate:
                return ApiResponse<DomainTreeDto>.Fail(ContentErrorCodes.ConcurrentUpdate);
            case ContentWrites.Outcome.UniqueViolation:
                return ApiResponse<DomainTreeDto>.Fail(ContentErrorCodes.NameTaken);
            default:
                return ApiResponse<DomainTreeDto>.Ok(await QueryTree(db.Domains.Where(d => d.Id == id)).SingleAsync(ct));
        }
    }
}
