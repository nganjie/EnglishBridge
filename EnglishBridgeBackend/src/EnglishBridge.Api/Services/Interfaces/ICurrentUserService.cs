using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>
/// Acteur de la requête en cours, lu depuis l'authentification : un compte connecté (son identifiant),
/// l'IA (jeton <c>Ai:Token</c>), ou la plateforme pour un travail hors requête (seed).
/// Une requête anonyme n'a pas d'identifiant.
/// </summary>
public interface ICurrentUserService : IAuditActorAccessor
{
    /// <summary>Vrai si le compte connecté a le rôle Admin.</summary>
    bool IsAdmin { get; }
}
