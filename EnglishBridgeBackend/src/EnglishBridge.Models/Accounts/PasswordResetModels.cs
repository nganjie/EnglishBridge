namespace EnglishBridge.Models.Accounts;

/// <summary>Demande d'un lien de réinitialisation : la réponse est la même que le compte existe ou non.</summary>
public sealed record ForgotPasswordRequest(string? Email);

/// <summary>Nouveau mot de passe, avec le jeton reçu par e-mail.</summary>
public sealed record ResetPasswordRequest(string? Token, string? NewPassword);
