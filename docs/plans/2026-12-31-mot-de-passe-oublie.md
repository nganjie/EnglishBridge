# Plan — Mot de passe oublié

Spec : [`2026-12-31-mot-de-passe-oublie-design.md`](../specs/2026-12-31-mot-de-passe-oublie-design.md) · Branche : `feature/mot-de-passe-oublie`

## Tâches

- [x] 1. Table `password_reset_tokens` (migration `AddPasswordResetTokens`), codes d'erreur `account.email_unavailable` et `account.invalid_reset_link`.
- [x] 2. `IEmailService` / `SmtpEmailService` (MailKit, options `Email`), `IPasswordResetService` / `PasswordResetService`, routes `forgot-password` et `reset-password` ; `Accounts:AppUrl`.
- [x] 3. Tests d'intégration avec un faux service d'e-mail : parcours complet, adresse inconnue, délai entre deux envois, lien expiré, SMTP absent.
- [x] 4. Frontend : lien sur la page de connexion, page `RecoveryPage` (deux modes) et `RecoveryApi` chargés à la demande ; tests.
- [x] 5. Déploiement et documentation : variables `SMTP_*` (compose, `.env.example`, DEPLOIEMENT), spec, plan, feuille de route, glossaire.

## Écarts

- Aucun.
