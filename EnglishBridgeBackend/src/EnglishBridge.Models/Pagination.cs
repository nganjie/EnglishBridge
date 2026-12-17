namespace EnglishBridge.Models;

public sealed record PageMeta(int Offset, int Limit, int Total);

public sealed record PaginatedResponse<T>(PageMeta Meta, IReadOnlyList<T> Data);
