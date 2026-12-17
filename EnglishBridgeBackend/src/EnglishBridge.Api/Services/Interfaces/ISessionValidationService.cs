namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Vérifie qu'un jeton d'accès valide en signature correspond encore à un compte actif.</summary>
public interface ISessionValidationService
{
    /// <summary>
    /// Faux si le compte n'existe plus, est désactivé ou si son tampon de sécurité a changé
    /// (mot de passe changé, rôle modifié). Le résultat est mis en cache une minute.
    /// </summary>
    Task<bool> IsCurrentAsync(Guid userId, string? stamp, CancellationToken ct);

    /// <summary>Oublie la valeur en cache après un changement de tampon : l'effet est immédiat sur ce serveur.</summary>
    void Forget(Guid userId);
}
