using System.Linq.Expressions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Entities.Extensions;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class ItemService(EnglishBridgeDataContext db, ICurrentUserService currentUser) : IItemService
{
    public const int MaxPageSize = 100;

    internal static readonly Expression<Func<Item, ItemDto>> ToDto = i => new ItemDto(
        i.Id,
        i.ThemeId,
        i.Level,
        i.Type,
        i.English,
        i.French,
        i.Phonetic,
        i.HumanAudioUrl,
        i.PronunciationCheckNeeded,
        i.Status,
        i.Source,
        i.Notes,
        i.Examples,
        i.Version,
        i.UpdatedAt,
        i.ImageUrl,
        i.ImageCredit);

    public async Task<ApiResponse<PaginatedResponse<ItemDto>>> ListAsync(ItemQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = db.Items.AsNoTracking();
        if (query.ThemeId is { } themeId)
        {
            items = items.Where(i => i.ThemeId == themeId);
        }

        if (query.Level is { } level)
        {
            items = items.Where(i => i.Level == level);
        }

        if (query.Type is { } type)
        {
            items = items.Where(i => i.Type == type);
        }

        if (query.Status is { } status)
        {
            items = items.Where(i => i.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var pattern = TextMatching.Contains(query.Q.Trim());
            items = items.Where(i => EF.Functions.ILike(i.English, pattern, TextMatching.EscapeCharacter)
                                     || EF.Functions.ILike(i.French, pattern, TextMatching.EscapeCharacter));
        }

        var offset = Math.Max(0, query.Offset);
        var limit = Math.Clamp(query.Limit, 1, MaxPageSize);
        var total = await items.CountAsync(ct);
        var page = await items
            .OrderBy(i => i.Level)
            .ThenBy(i => i.English)
            .ThenBy(i => i.Id)
            .Skip(offset)
            .Take(limit)
            .Select(ToDto)
            .ToListAsync(ct);

        return ApiResponse<PaginatedResponse<ItemDto>>.Ok(new PaginatedResponse<ItemDto>(new PageMeta(offset, limit, total), page));
    }

    public async Task<ApiResponse<ItemDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var item = await db.Items.AsNoTracking().Where(i => i.Id == id).Select(ToDto).FirstOrDefaultAsync(ct);
        return item is null ? ApiResponse<ItemDto>.Fail(ContentErrorCodes.NotFound) : ApiResponse<ItemDto>.Ok(item);
    }

    public async Task<ApiResponse<ItemDto>> CreateAsync(SaveItemRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var refusal = await CheckAsync(request, null, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        var (status, source) = ContentAuthorship.For(currentUser);
        var item = new Item
        {
            ThemeId = request.ThemeId,
            English = string.Empty,
            French = string.Empty,
            Status = status,
            Source = source,
        };
        Apply(item, request);
        db.Items.Add(item);

        return await SaveAndReturnAsync(item.Id, ct);
    }

    public async Task<ApiResponse<ItemDto>> UpdateAsync(Guid id, SaveItemRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (item is null)
        {
            return ApiResponse<ItemDto>.Fail(ContentErrorCodes.NotFound);
        }

        var refusal = await CheckAsync(request, id, ct);
        if (refusal is not null)
        {
            return refusal;
        }

        db.ExpectVersion(item, request.Version!.Value);
        item.ThemeId = request.ThemeId;
        Apply(item, request);
        item.Status = ContentAuthorship.AfterUpdate(currentUser, item.Status);

        return await SaveAndReturnAsync(id, ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (item is null)
        {
            return ApiResponse.Fail(ContentErrorCodes.NotFound);
        }

        db.Items.Remove(item);
        return await db.TrySaveAsync(ct) == ContentWrites.Outcome.Saved
            ? ApiResponse.Ok()
            : ApiResponse.Fail(ContentErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<IReadOnlyList<ItemDto>>> GetValidatedForThemeAsync(Guid themeId, CefrLevel? level, CancellationToken ct)
    {
        if (!await db.Themes.AnyAsync(t => t.Id == themeId && t.IsActive && t.Domain!.IsActive, ct))
        {
            return ApiResponse<IReadOnlyList<ItemDto>>.Fail(ContentErrorCodes.NotFound);
        }

        var items = db.Items.AsNoTracking().Where(i => i.ThemeId == themeId && i.Status == ContentStatus.Validated);
        if (level is { } l)
        {
            items = items.Where(i => i.Level == l);
        }

        IReadOnlyList<ItemDto> result = await items.OrderBy(i => i.Level).ThenBy(i => i.English).Select(ToDto).ToListAsync(ct);
        return ApiResponse<IReadOnlyList<ItemDto>>.Ok(result);
    }

    /// <summary>Champs, puis exemple obligatoire, puis thème existant, puis doublon dans le thème.</summary>
    private async Task<ApiResponse<ItemDto>?> CheckAsync(SaveItemRequest request, Guid? exceptId, CancellationToken ct)
    {
        var validation = Validate(request, exceptId is not null);
        if (!validation.IsValid)
        {
            return validation.ToFailure<ItemDto>();
        }

        if (request.Examples is not { Count: > 0 })
        {
            return ApiResponse<ItemDto>.Fail(ContentErrorCodes.ExampleRequired);
        }

        if (!await db.Themes.AnyAsync(t => t.Id == request.ThemeId, ct))
        {
            return ApiResponse<ItemDto>.Fail(ContentErrorCodes.ParentNotFound);
        }

        var existing = await FindDuplicateAsync(request.ThemeId, request.English!, request.Type!.Value, exceptId, ct);
        return existing is null ? null : ApiResponse<ItemDto>.Fail(ContentErrorCodes.Duplicate, data: existing);
    }

    internal static RequestValidation Validate(SaveItemRequest request, bool versionRequired)
    {
        var validation = new RequestValidation()
            .Defined("level", request.Level)
            .Defined("type", request.Type)
            .Required("english", request.English, RequestValidation.TextMaxLength)
            .Required("french", request.French, RequestValidation.TextMaxLength)
            .Optional("phonetic", request.Phonetic, RequestValidation.NameMaxLength)
            .Optional("notes", request.Notes, RequestValidation.LongTextMaxLength)
            .WikimediaAudio("human_audio_url", request.HumanAudioUrl)
            .WikimediaImage("image_url", "image_credit", request.ImageUrl, request.ImageCredit)
            .BilingualList("examples", request.Examples, atLeastOne: false);

        return versionRequired ? validation.Present("version", request.Version) : validation;
    }

    private Task<ItemDto?> FindDuplicateAsync(Guid themeId, string english, ItemType type, Guid? exceptId, CancellationToken ct)
    {
        var normalized = TextNormalization.Normalize(english);
        return db.Items
            .AsNoTracking()
            .Where(i => i.ThemeId == themeId && i.NormalizedEnglish == normalized && i.Type == type && i.Id != exceptId)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);
    }

    private static void Apply(Item item, SaveItemRequest request)
    {
        item.Level = request.Level!.Value;
        item.Type = request.Type!.Value;
        item.English = RequestValidation.Clean(request.English!);
        item.French = RequestValidation.Clean(request.French!);
        item.Phonetic = RequestValidation.CleanOptional(request.Phonetic);
        item.Notes = RequestValidation.CleanOptional(request.Notes);
        item.Examples = RequestValidation.Clean(request.Examples);
        item.HumanAudioUrl = RequestValidation.CleanOptional(request.HumanAudioUrl);
        item.PronunciationCheckNeeded = request.PronunciationCheckNeeded;
        item.ImageUrl = RequestValidation.CleanOptional(request.ImageUrl);
        item.ImageCredit = item.ImageUrl is null ? null : RequestValidation.CleanOptional(request.ImageCredit);
    }

    private async Task<ApiResponse<ItemDto>> SaveAndReturnAsync(Guid id, CancellationToken ct)
        => await db.TrySaveAsync(ct) switch
        {
            ContentWrites.Outcome.ConcurrentUpdate => ApiResponse<ItemDto>.Fail(ContentErrorCodes.ConcurrentUpdate),
            ContentWrites.Outcome.UniqueViolation => ApiResponse<ItemDto>.Fail(ContentErrorCodes.Duplicate),
            _ => await GetAsync(id, ct),
        };
}
