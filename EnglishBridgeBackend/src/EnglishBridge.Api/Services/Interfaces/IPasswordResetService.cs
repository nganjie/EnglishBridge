using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Mot de passe oublié : lien par e-mail, puis nouveau mot de passe (spec mot-de-passe-oublie).</summary>
public interface IPasswordResetService
{
    /// <summary>
    /// Envoie un lien de réinitialisation si un compte actif a cette adresse. La réponse est la même dans tous les cas,
    /// pour ne pas révéler quelles adresses ont un compte ; seule l'absence de serveur SMTP est signalée.
    /// </summary>
    Task<ApiResponse> RequestAsync(ForgotPasswordRequest request, CancellationToken ct);

    /// <summary>Remplace le mot de passe ; le lien est consommé et les sessions ouvertes sont fermées.</summary>
    Task<ApiResponse> ResetAsync(ResetPasswordRequest request, CancellationToken ct);
}
