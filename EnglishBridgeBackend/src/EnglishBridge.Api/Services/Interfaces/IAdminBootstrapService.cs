using EnglishBridge.Entities.Data;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Premier administrateur (spec comptes, C4 et C8).</summary>
public interface IAdminBootstrapService
{
    /// <summary>Au démarrage : donne le rôle Admin aux comptes existants listés dans <c>Accounts:AdminEmails</c>.</summary>
    Task ApplyConfiguredAdminsAsync(CancellationToken ct);

    /// <summary>À l'inscription : donne le rôle Admin si l'e-mail est listé. Renvoie vrai si le compte est devenu admin.</summary>
    Task<bool> PromoteIfConfiguredAsync(User user, CancellationToken ct);
}
