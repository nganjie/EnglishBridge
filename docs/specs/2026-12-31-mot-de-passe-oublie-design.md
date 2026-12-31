# Design — Mot de passe oublié

Date : 2026-12-31
Statut : Implémentée — demandée par le propriétaire le 2026-12-31 (« ok fais-le », après la proposition de la fonctionnalité)

## Besoin

Un apprenant qui oublie son mot de passe est bloqué : seul un administrateur pouvait le réinitialiser, et l'administrateur lui-même n'avait aucun recours. Il faut pouvoir choisir un nouveau mot de passe à partir d'un lien reçu par e-mail.

## Décisions

| # | Décision |
| --- | --- |
| MO1 | Lien « Mot de passe oublié ? » sur la page de connexion → page `/mot-de-passe-oublie` (adresse e-mail) → e-mail avec un lien `/reinitialiser-mot-de-passe?token=…` → nouveau mot de passe et confirmation → connexion. |
| MO2 | Le jeton est un nombre aléatoire de 256 bits ; seul son hachage SHA-256 est en base (`password_reset_tokens`). Valable **une heure**, à usage unique ; un nouveau lien remplace les précédents non utilisés. |
| MO3 | La réponse à la demande est **la même que le compte existe ou non** (pas d'énumération des adresses). Un compte désactivé ne reçoit rien. Un seul e-mail toutes les 2 minutes par compte ; les deux routes ont la limite de tentatives de la connexion. |
| MO4 | Envoi par **SMTP** (bibliothèque MailKit), réglé par variables d'environnement (`SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM`). Sans réglage, la demande répond `503 account.email_unavailable` et la page le dit ; la réinitialisation par un administrateur reste possible. L'adresse du site dans le lien vient de `Accounts:AppUrl`. |
| MO5 | Le nouveau mot de passe suit les règles de l'inscription (8 caractères, pas un mot de passe courant). Après réinitialisation : sessions ouvertes fermées (nouveau tampon de sécurité), verrouillage levé, mot de passe temporaire éventuel oublié. L'utilisateur se reconnecte lui-même. |
| MO6 | Routes `POST /api/account/forgot-password` et `POST /api/account/reset-password`, sans authentification. |

## Hors périmètre

- E-mails en HTML et autres e-mails (bienvenue, bilan hebdomadaire par e-mail).
- Vérification de l'adresse e-mail à l'inscription.
