# Design — Session par jeton JWT seul

Date : 2026-12-18
Statut : Implémentée (décision du propriétaire, 2026-12-18 : « ne mets rien dans un cookie, le jeton JWT seul suffit »)
Dépend de : `comptes` (modifie C1 et C7), `conteneur-frontend`
Branche : `feature/session-jwt`
Plan : [`docs/plans/2026-12-18-session-jwt.md`](../plans/2026-12-18-session-jwt.md)

## Objectif

Simplifier la session : **un seul jeton, le JWT**. Plus de jeton de renouvellement, plus de cookie.

## Décisions

| # | Décision |
| --- | --- |
| S1 | **Le JWT est la session** (valable 2 jours, inchangé). Le jeton de renouvellement, son cookie et la table `refresh_tokens` sont supprimés. |
| S2 | **Le navigateur garde le JWT** : `localStorage` avec « Rester connecté » (coché par défaut), sinon `sessionStorage` (oublié à la fermeture du navigateur). Au démarrage, un jeton encore valable rétablit la session ; un jeton expiré est effacé. |
| S3 | **Renouvellement automatique** (service TypeScript, C7) : `POST /api/account/refresh`, appelé avec le JWT encore valable, renvoie un nouveau JWT de 2 jours. Le service le fait au démarrage et un jour avant l'expiration : un apprenant actif reste connecté ; après 2 jours sans venir, il se reconnecte. |
| S4 | **Réponse 401** sur un appel de l'API : la session est fermée et l'apprenant revient à la connexion (avec la page d'origine). |
| S5 | **Déconnexion** : le jeton est effacé du navigateur et le tampon de sécurité du compte change (les jetons déjà émis sont refusés). Changement ou réinitialisation de mot de passe, désactivation, suppression : inchangés (le tampon change). |
| S6 | **Plus de protection propre aux cookies** : l'en-tête `X-Requested-With` n'est plus exigé, l'API n'accepte plus les cookies en CORS (l'origine du site reste autorisée), le frontend n'envoie plus `withCredentials`. |

## Limite acceptée

Un script malveillant qui réussirait à s'exécuter dans la page pourrait lire le jeton (il est dans le stockage du navigateur) et l'utiliser jusqu'à 2 jours, ou jusqu'à la déconnexion ou au changement de mot de passe. Les protections d'Angular contre l'injection de script restent la première défense.

## Tests attendus

- API : `refresh` sans jeton → 401 ; avec un jeton valable → nouveau jeton ; après déconnexion, l'ancien jeton est refusé ; plus aucun cookie posé.
- Frontend : session rétablie depuis le stockage au démarrage ; jeton expiré effacé ; « Rester connecté » choisit le stockage ; renouvellement programmé ; 401 → connexion.
- Navigateur (conteneurs locaux, trois sous-domaines) : inscription, rechargement : toujours connecté, sans cookie.
