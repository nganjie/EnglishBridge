namespace EnglishBridge.Api.Services.Interfaces;

public interface IContentSeedService
{
    /// <summary>
    /// Crée les domaines et thèmes initiaux du cahier des charges si aucun domaine n'a jamais
    /// existé. Renvoie <c>true</c> si quelque chose a été créé.
    /// </summary>
    Task<bool> SeedAsync(CancellationToken ct);
}
