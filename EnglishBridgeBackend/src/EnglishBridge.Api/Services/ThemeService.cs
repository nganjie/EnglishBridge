using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ThemeService(EnglishBridgeDataContext db) : IThemeService
{
    public async Task<ApiResponse<ThemeDto>> CreateAsync(CreateThemeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = Validate(request.Name, request.Description);
        if (!validation.IsValid)
        {
            return validation.ToFailure<ThemeDto>();
        }

        if (!await db.Domains.AnyAsync(d => d.Id == request.DomainId, ct))
        {
            return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var name = RequestValidation.Clean(request.Name!);
        if (await IsNameTakenAsync(request.DomainId, name, null, ct))
        {
            return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.NameTaken);
        }

        var theme = new Theme
        {
            DomainId = request.DomainId,
            Name = name,
            Description = RequestValidation.CleanOptional(request.Description),
            Position = await NextPositionAsync(request.DomainId, ct),
        };
        db.Themes.Add(theme);

        return await SaveAndReturnAsync(theme.Id, ct);
    }

    public async Task<ApiResponse<ThemeDto>> UpdateAsync(Guid id, UpdateThemeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = Validate(request.Name, request.Description);
        if (!validation.IsValid)
        {
            return validation.ToFailure<ThemeDto>();
        }

        var theme = await db.Themes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (theme is null)
        {
            return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.NotFound);
        }

        var moved = theme.DomainId != request.DomainId;
        if (moved && !await db.Domains.AnyAsync(d => d.Id == request.DomainId, ct))
        {
            return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var name = RequestValidation.Clean(request.Name!);
        if (await IsNameTakenAsync(request.DomainId, name, id, ct))
        {
            return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.NameTaken);
        }

        db.ExpectVersion(theme, request.Version);
        if (moved)
        {
            theme.Position = await NextPositionAsync(request.DomainId, ct);
            theme.DomainId = request.DomainId;
        }

        theme.Name = name;
        theme.Description = RequestValidation.CleanOptional(request.Description);
        theme.IsActive = request.IsActive;

        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var theme = await db.Themes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (theme is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        if (await db.Items.AnyAsync(i => i.ThemeId == id, ct) || await db.Lessons.AnyAsync(l => l.ThemeId == id, ct))
        {
            return ApiResponse.Fail(ContentErrorCodes.NotEmpty);
        }

        db.Themes.Remove(theme);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse> ReorderAsync(Guid domainId, ReorderRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!await db.Domains.AnyAsync(d => d.Id == domainId, ct))
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        var themes = await db.Themes.Where(t => t.DomainId == domainId).ToListAsync(ct);
        if (!Ordering.IsExactPermutation(request.Ids, themes.Select(t => t.Id)))
        {
            return ApiResponse.Fail(ContentErrorCodes.InvalidOrder);
        }

        Ordering.Apply(themes, request.Ids!, (t, position) => t.Position = position);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    private static RequestValidation Validate(string? name, string? description)
        => new RequestValidation()
            .Required("name", name, RequestValidation.NameMaxLength)
            .Optional("description", description, RequestValidation.TextMaxLength);

    private Task<bool> IsNameTakenAsync(Guid domainId, string name, Guid? exceptId, CancellationToken ct)
    {
        var pattern = TextMatching.Literal(name);
        return db.Themes.AnyAsync(
            t => t.DomainId == domainId && t.Id != exceptId && EF.Functions.ILike(t.Name, pattern, TextMatching.EscapeCharacter),
            ct);
    }

    private async Task<int> NextPositionAsync(Guid domainId, CancellationToken ct)
        => (await db.Themes.Where(t => t.DomainId == domainId).Select(t => (int?)t.Position).MaxAsync(ct) ?? -1) + 1;

    private async Task<ApiResponse<ThemeDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
    {
        switch (await db.TrySaveAsync(ct))
        {
            case ContentWrites.Outcome.ConcurrentUpdate:
                return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.ConcurrentUpdate);
            case ContentWrites.Outcome.UniqueViolation:
                return ApiResponse<ThemeDto>.Fail(ContentErrorCodes.NameTaken);
            default:
                var dto = await db.Themes
                    .AsNoTracking()
                    .Where(t => t.Id == id)
                    .Select(t => new ThemeDto(t.Id, t.DomainId, t.Name, t.Description, t.Position, t.IsActive, t.Version, t.Items.Count, t.Lessons.Count))
                    .SingleAsync(ct);
                return ApiResponse<ThemeDto>.Ok(dto);
        }
    }
}
