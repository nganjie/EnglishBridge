namespace EnglishBridge.Api.Services;

/// <summary>Réordonnancement : la nouvelle liste doit reprendre exactement les éléments existants.</summary>
internal static class Ordering
{
    public static bool IsExactPermutation(IReadOnlyList<Guid>? requested, IEnumerable<Guid> existing)
    {
        if (requested is null)
        {
            return false;
        }

        var expected = existing.ToHashSet();
        return requested.Count == expected.Count && requested.Distinct().Count() == requested.Count && requested.All(expected.Contains);
    }

    public static void Apply<T>(IEnumerable<T> entities, IReadOnlyList<Guid> order, Action<T, int> setPosition)
        where T : Entities.Data.EntityBase
    {
        var byId = entities.ToDictionary(e => e.Id);
        for (var i = 0; i < order.Count; i++)
        {
            setPosition(byId[order[i]], i);
        }
    }
}
