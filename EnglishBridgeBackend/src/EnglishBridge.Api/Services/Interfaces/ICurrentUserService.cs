using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>
/// Acteur de la requête en cours. Avant l'authentification (fonctionnalité « mise-en-ligne »),
/// toute requête HTTP est attribuée au propriétaire ; un travail hors requête (seed) à la plateforme.
/// </summary>
public interface ICurrentUserService : IAuditActorAccessor;
