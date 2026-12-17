# Design — Comptes

Date : 2026-12-17
Statut : Brouillon (décisions C1 à C10 à valider)
Branche : `feature/comptes`
Plan : `docs/plans/2026-12-17-comptes.md` (après validation)

## Objectif

N'importe qui peut **créer un compte**, se connecter et retrouver **sa propre progression**. Deux rôles : **Apprenant** (apprendre, réviser) et **Admin** (gérer le contenu, en plus d'apprendre). L'administration et les données d'apprentissage ne sont accessibles qu'à la bonne personne.

Cahier des charges : « Administration » (rôles distincts, ouverture à d'autres apprenants). Dossier technique : « Sécurité » (compte personnel, ASP.NET Core Identity). Décision du 2026-12-17 : inscriptions ouvertes.

## Problème / état actuel

- L'API n'a aucun compte : `CurrentUserService` (`EnglishBridge.Api/Services/CurrentUserService.cs`) considère toute requête sans jeton comme le **propriétaire**, identifiant fixe `OwnerId`. Quiconque atteint l'API est administrateur.
- `[OwnerOnly]` protège `/api/admin/*` contre l'IA, pas contre un visiteur.
- Le frontend n'a ni connexion, ni inscription, ni garde de route ; le lien « Administration » est visible par tous.
- Le journal des actions (`audit_log`) attribue les écritures humaines à `OwnerId`.
- La fonctionnalité suivante (`revision-fsrs`) a besoin d'un `user_id` pour rattacher les cartes à un apprenant.

## Décisions (à valider avec le propriétaire)

| # | Question | Proposition |
| --- | --- | --- |
| C1 | Mécanisme | **ASP.NET Core Identity** (stockage des comptes, hachage des mots de passe, verrouillage) dans la base existante. Session par **cookie `HttpOnly`, `Secure`, `SameSite=Strict`** posé par l'API, plutôt qu'un jeton JWT gardé par le navigateur : l'API sert elle-même le frontend (même origine), donc un cookie suffit, n'est pas lisible par JavaScript (pas de vol de jeton par une faille XSS) et ne demande pas de gestion de renouvellement. Protection CSRF par `SameSite=Strict` et un en-tête obligatoire `X-Requested-With` sur toute écriture. Le jeton de l'IA reste inchangé (en-tête `Authorization`). *Écart avec le dossier technique, qui prévoyait JWT.* |
| C2 | Inscription | **E-mail, prénom (nom affiché), mot de passe**, et **niveau de départ** (A1 à C2, A1 par défaut, comme la maquette). Le compte est utilisable tout de suite. |
| C3 | Confirmation d'e-mail et mot de passe oublié | **Hors V1** : aucun service d'envoi d'e-mails n'existe encore. Ils arrivent avec `mise-en-ligne`, avec le choix du fournisseur. En attendant, un **admin peut réinitialiser** le mot de passe d'un compte (mot de passe temporaire affiché une fois, à changer à la connexion suivante). |
| C4 | Premier administrateur | Le rôle Admin est donné au compte dont l'e-mail figure dans la configuration `Accounts:AdminEmails` (variables d'environnement ou user-secrets, jamais dans le dépôt), à l'inscription ou au démarrage de l'API si le compte existe déjà. Un admin peut ensuite **donner ou retirer** le rôle Admin depuis l'administration ; il ne peut pas se le retirer à lui-même. |
| C5 | Rôles | **Apprenant** pour tout compte ; **Admin** en plus pour les administrateurs, qui gardent donc leur propre progression. Toute route `/api/admin/*` exige Admin ; les routes d'apprentissage exigent un compte connecté. |
| C6 | Mot de passe et protection | **10 caractères minimum**, sans règle de composition imposée (recommandation NIST), refus des 1 000 mots de passe les plus courants. **Verrouillage** 15 minutes après 5 échecs. **Limitation de débit** sur la connexion et l'inscription (10 requêtes par minute et par adresse IP). Message d'échec identique que l'e-mail existe ou non. |
| C7 | Durée de session | « Rester connecté » coché par défaut : cookie de **30 jours glissants** ; sinon, cookie de session du navigateur. Déconnexion explicite. Changer son mot de passe déconnecte les autres appareils. |
| C8 | Contenu existant et journal | Le contenu n'appartient à personne : rien ne change. Dans `audit_log`, les écritures attribuées à `OwnerId` sont **réattribuées au premier admin** au moment où son compte est créé. `OwnerId` disparaît du code. |
| C9 | Profil et données personnelles | Page **Profil** : nom affiché, niveau, e-mail (lecture seule), changement de mot de passe, déconnexion, et **suppression du compte** (confirmation par mot de passe ; supprime la progression, anonymise ses lignes du journal). Le dernier admin ne peut pas supprimer son compte. |
| C10 | Administration des comptes | Page **Comptes** dans l'administration (section Suivi) : liste paginée (nom, e-mail, rôle, inscription, dernière connexion), recherche, donner / retirer Admin, **désactiver / réactiver** un compte, réinitialiser le mot de passe (C3). |

## Périmètre

### A. Données (entités, migration)

- Tables d'Identity, renommées en snake_case comme le reste de la base : `users`, `roles`, `user_roles`, `user_logins`, `user_claims`, `role_claims`, `user_tokens`. Clés `uuid` v7.
- `users` ajoute : `display_name`, `starting_level`, `created_at`, `last_login_at`, `is_disabled`, `must_change_password`.
- Rôles `Learner` et `Admin` créés par la migration.
- Migration de données pour C8 (réattribution du journal, faite par le service au premier admin).

### B. Services

- `IAccountService` / `AccountService` : inscription, connexion, déconnexion, profil, changement de mot de passe, suppression du compte.
- `IUserAdminService` / `UserAdminService` : liste, rôle Admin, désactivation, réinitialisation (C10), garde-fous (dernier admin, soi-même).
- `ICurrentUserService` : lit l'utilisateur connecté depuis le cookie (`ActorType.User`, `ActorId` = son identifiant, `IsAdmin`) ou l'IA depuis son jeton ; aucun acteur par défaut.
- `IAdminBootstrapService` : applique `Accounts:AdminEmails` au démarrage (C4) et la réattribution du journal (C8).

### C. Contrôleurs

| Méthode | Route | Rôle | Corps / réponse |
| --- | --- | --- | --- |
| POST | `/api/account/register` | visiteur | `email`, `display_name`, `password`, `starting_level` → profil, cookie posé |
| POST | `/api/account/login` | visiteur | `email`, `password`, `remember_me` → profil, cookie posé |
| POST | `/api/account/logout` | connecté | — |
| GET | `/api/account/me` | connecté | profil (`id`, `email`, `display_name`, `starting_level`, `roles`, `must_change_password`) ; 401 sinon |
| PUT | `/api/account/me` | connecté | `display_name`, `starting_level` |
| PUT | `/api/account/password` | connecté | `current_password`, `new_password` |
| DELETE | `/api/account/me` | connecté | `password` (C9) |
| GET | `/api/admin/users?q=&offset=&limit=` | Admin | liste paginée |
| PUT | `/api/admin/users/{id}/admin` | Admin | `is_admin` |
| PUT | `/api/admin/users/{id}/disabled` | Admin | `is_disabled` |
| POST | `/api/admin/users/{id}/reset-password` | Admin | → mot de passe temporaire (affiché une fois) |

Routes existantes : `/api/admin/*` passent de `[OwnerOnly]` à **Admin** ; les routes de consultation (`/api/domains`, `/api/themes/*`) exigent un compte connecté ; `/api/ai/*` ne change pas. Codes d'erreur : `auth.unauthenticated` (401), `auth.forbidden` (403), `account.email_taken`, `account.invalid_credentials`, `account.locked`, `account.disabled`, `account.weak_password`, `account.last_admin`.

### D. Frontend

- **Connexion** et **inscription** selon la maquette (panneau illustré à gauche sur ordinateur, formulaire à droite ; plein écran sur mobile), avec choix du niveau de départ. Erreurs sous les champs ; afficher / masquer le mot de passe.
- `AuthService` (`core/auth/`) : profil courant en signal, chargé au démarrage par `/api/account/me`. Intercepteur HTTP : ajoute `X-Requested-With`, et sur 401 renvoie à la connexion en gardant la page demandée.
- **Gardes de route** : espace apprenant pour un compte connecté, `/admin` pour Admin. Un visiteur arrive sur la connexion.
- Menu : entrée **Administration** seulement pour un admin ; avatar et nom en bas du menu latéral, menant au **Profil**.
- **Profil** (C9) selon la maquette : nom, niveau, changement de mot de passe, déconnexion, suppression du compte (dialogue de confirmation).
- Écran **« Choisis un nouveau mot de passe »** quand `must_change_password` (C3).
- Administration : page **Comptes** (C10).

### E. MCP

Aucun changement : l'IA garde son jeton et n'a accès ni aux comptes ni aux routes d'apprentissage.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| E-mail déjà utilisé à l'inscription | 409 `account.email_taken` |
| Mauvais e-mail ou mot de passe | 401 `account.invalid_credentials`, même message dans les deux cas |
| 5 échecs de connexion | 423 `account.locked` pendant 15 minutes |
| Compte désactivé | 403 `account.disabled` à la connexion ; ses sessions ouvertes sont refusées à la requête suivante |
| Admin qui se retire le rôle, ou dernier admin supprimé / désactivé | 409 `account.last_admin` (ou refus pour soi-même) |
| Session expirée pendant une saisie | 401 : retour à la connexion, puis à la page d'origine |
| Requête d'écriture sans `X-Requested-With` | 400, protège contre le CSRF |
| `Accounts:AdminEmails` vide | Aucun admin désigné automatiquement ; l'API démarre et l'indique dans le journal du serveur |

## Tests attendus

- **Services** : inscription (valide, e-mail pris, mot de passe faible), connexion (juste, faux, verrouillage, compte désactivé), changement et réinitialisation de mot de passe, suppression du compte, garde-fous du dernier admin, désignation par configuration et réattribution du journal.
- **API sur PostgreSQL** : chaque route d'administration refusée sans connexion (401), à un apprenant (403) et à l'IA (403) ; routes de consultation refusées sans connexion ; cookie `HttpOnly` / `SameSite=Strict` ; refus sans `X-Requested-With`.
- **Frontend** : `AuthService`, intercepteur (401 → connexion avec retour), gardes, formulaires de connexion et d'inscription (validation, erreurs serveur), profil, page Comptes ; captures 360 et 1280 px, clair et sombre.

## Non-objectifs

- Confirmation d'e-mail, mot de passe oublié par e-mail (avec `mise-en-ligne`).
- Connexion par Google, Apple ou autre fournisseur externe.
- Double authentification.
- OAuth pour le serveur MCP (avec `mise-en-ligne`).

## Risques et limites connues

- **Sans e-mail**, un apprenant qui oublie son mot de passe dépend d'un admin (C3) jusqu'à la mise en ligne.
- **Inscriptions ouvertes sans vérification d'e-mail** : des comptes jetables restent possibles ; la limitation de débit (C6) et la désactivation (C10) les contiennent.
- **HTTPS** : le cookie `Secure` exige HTTPS en production (prévu par `mise-en-ligne`) ; en local, l'attribut est relâché en développement seulement.
