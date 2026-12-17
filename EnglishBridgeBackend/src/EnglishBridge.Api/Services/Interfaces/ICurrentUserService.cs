using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>
/// Acteur de la requête en cours. Un appel portant le jeton de l'IA (<c>Ai:Token</c>) est celui de l'IA ;
/// avant l'authentification (fonctionnalité « mise-en-ligne »), tout autre appel HTTP est attribué au
/// propriétaire ; un travail hors requête (seed) à la plateforme.
/// </summary>
public interface ICurrentUserService : IAuditActorAccessor
{
    /// <summary>Vrai si la requête présente un jeton qui n'est pas reconnu : elle doit être refusée.</summary>
    bool HasInvalidToken { get; }
}
