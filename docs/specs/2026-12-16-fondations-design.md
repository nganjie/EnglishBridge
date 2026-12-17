# Design — Fondations du projet

Date : 2026-12-16
Statut : Implémentée (à la fusion de `feature/fondations` dans `develop`)
Branche : `feature/fondations`
Plan : [`docs/plans/2026-12-16-fondations.md`](../plans/2026-12-16-fondations.md)

## Objectif

Disposer d'un socle propre, qui compile, tourne en local et est vérifié automatiquement, sur lequel chaque fonctionnalité de la version 1 viendra se poser sans retouche de structure. Aucune fonctionnalité métier n'est livrée ici.

## Problème / état actuel

Le commit d'initialisation (`cc85b19`) contient :

- `EnglishBridgeBackend/` : un projet ASP.NET Core (.NET 10) unique.
  - **Ne compile pas** : `Entities/EnglishBridgeDataContext.cs` n'hérite pas de `DbContext` mais appelle `base(options)` et `Database`.
  - Contient du code repris d'un autre projet sans rapport : `Classroom*`, `School*`, `RabbitConfiguration`, `SmtpSettings`, `Sentry`, `CredentialEncryptionKey`, `TrackingBaseUrl`, extensions PostgreSQL `pg_trgm` et `unaccent` commentées « Sprint 37 », classes `LookupDto`.
  - Contient une **chaîne de connexion avec mot de passe en commentaire** (`EnglishBridgeDataContext.cs`), désormais dans l'historique Git.
  - Exemple `WeatherForecast` du modèle de projet.
  - Packages `EF InMemory` et `NeinLinq` sans usage justifié.
- `EnglishBridge.Web/` : une application Angular 22 vide, en `NgModule` (`standalone: false` dans les schematics), sans zone.js, avec Vitest.
- `.vs/` (fichiers locaux de Visual Studio) versionné.
- Ni CI, ni environnement de base de données local, ni conventions écrites (désormais dans `docs/`).

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| D1 | Noms des dossiers racine | **Inchangés** : `EnglishBridgeBackend/` (solution `EnglishBridgeBackend.slnx`) et `EnglishBridge.Web/` (projet Angular `EnglishBridge.Web`) | validée (choix du propriétaire) |
| D2 | Angular : `NgModule` ou standalone | **`NgModule`** : `AppModule` et `AppRoutingModule` conservés, `SharedModule`, un module par fonctionnalité chargé à la demande ; signals + OnPush dans les composants | validée (choix du propriétaire) |
| D3 | Découpage backend | 4 projets : `Models`, `Entities`, `Api`, `Mcp` ; dans l'API, uniquement `Controllers/` et `Services/` (interfaces dans `Services/Interfaces/`), plus `Extensions/` pour le câblage de démarrage (voir [ARCHITECTURE.md](../ARCHITECTURE.md)) ; `Mcp` est créé vide ici et rempli dans la fonctionnalité `serveur-mcp` | validée (structure demandée par le propriétaire, dossier `Extensions/` validé) |
| D4 | Base de tests | PostgreSQL réel : base temporaire créée sur l'instance existante (`ConnectionStrings__Tests`) puis supprimée ; service PostgreSQL du runner en CI ; suppression d'EF InMemory | proposée |
| D5 | Packages NuGet | Versions centralisées (`Directory.Packages.props`) ; suppression de `NeinLinq` (réintroduit plus tard seulement si un besoin réel apparaît) ; ajout de `EFCore.NamingConventions` | proposée |
| D6 | Assertions de test | Shouldly (licence libre ; FluentAssertions est devenu payant en v8) | proposée |
| D8 | PostgreSQL et Docker | PostgreSQL toujours **hors** de tout Docker Compose : installé sur le poste, conteneur indépendant déjà en place sur le VPS. Pas de Nginx : l'API servira le frontend compilé (spec `mise-en-ligne`) | validée (demandée par le propriétaire) |
| D7 | Version de PostgreSQL | **PostgreSQL 16**, celle déjà installée ; la même version en local, sur le VPS et en CI | validée |

## Périmètre

### A. Nettoyage

- Retirer `.vs/` du dépôt ; `.gitignore` racine couvrant .NET, Node/Angular, IDE, fichiers d'environnement (`.env`).
- Supprimer `WeatherForecast*`, le code repris de l'autre projet, la chaîne de connexion commentée.
- `.editorconfig` racine (C# et TypeScript), reprenant celui d'Angular pour le frontend.

### B. Solution backend

```
EnglishBridgeBackend/
├── EnglishBridgeBackend.slnx
├── Directory.Build.props
├── Directory.Packages.props
├── src/
│   ├── EnglishBridge.Models/        ApiResponse, ApiResponse<T>, PageMeta, PaginatedResponse<T>, HealthDto
│   ├── EnglishBridge.Entities/      EnglishBridgeDataContext (sans entité métier), Data/EntityBase.cs, fabrique pour dotnet ef
│   ├── EnglishBridge.Api/
│   │   ├── Controllers/             HealthController
│   │   ├── Services/
│   │   │   ├── Interfaces/          IHealthService
│   │   │   └── HealthService.cs
│   │   ├── Extensions/              ServiceCollectionExtensions, ApplicationBuilderExtensions, GlobalExceptionHandler
│   │   └── Program.cs
│   └── EnglishBridge.Mcp/           squelette : Program.cs
└── tests/
    └── EnglishBridge.Tests/         Fixtures/ (fabrique + conteneur PostgreSQL), Services/, Controllers/
```

- `EnglishBridgeDataContext : DbContext` (le nom existant est conservé, l'héritage manquant est corrigé), configuré par injection (`AddDbContext` + `UseNpgsql` + `UseSnakeCaseNamingConvention`), plus de `ConnectionStringProvider` statique. Une fabrique `IDesignTimeDbContextFactory` dans `Entities` pour `dotnet ef`. Les migrations seront générées dans `Entities/Migrations/`.
- `EntityBase` : `Id` (`Guid.CreateVersion7()`), base de toutes les entités à venir.
- Sérialisation JSON snake_case + énumérations en chaînes.
- `GlobalExceptionHandler` : toute exception non gérée → `ApiResponse` 500.
- `GET /api/health` : `HealthController` → `IHealthService`, qui vérifie la connexion à la base et renvoie `ApiResponse<HealthDto>` (200, ou 503 si la base est injoignable). Premier exemple complet du chemin contrôleur → interface → service → DbContext.
- OpenAPI en développement ; CORS pour `http://localhost:4200` en développement.
- Options typées validées au démarrage (`ConnectionStrings:Default` obligatoire).

### C. Frontend

- Dossier et nom du projet conservés (D1). Organisation en modules conservée (D2) : `AppModule` reçoit les providers globaux (zoneless, `HttpClient`), création de `SharedModule`.
- Arborescence `core/`, `shared/`, `features/`, `admin/` créée (fichiers `.gitkeep`).
- `styles/_tokens.scss` avec les jetons de [FRONTEND.md](../FRONTEND.md), importé dans `styles.scss`.
- `environment.ts` avec l'URL de l'API ; proxy de développement `/api` → API locale.
- Page d'accueil provisoire qui appelle `/api/health` et affiche l'état : preuve que la chaîne complète fonctionne.

### D. Environnement local

- PostgreSQL : l'instance **déjà installée** sur le poste. Pas de Docker Compose de développement.
- Base `englishbridge` et compte dédié, créés une fois (commandes SQL documentées dans le README) ; ce compte a le droit `CREATEDB` pour les bases de test temporaires.
- Connexions fournies par `dotnet user-secrets` (jamais dans `appsettings*.json`) : `ConnectionStrings:Default` pour l'API, `ConnectionStrings:Tests` pour le projet de tests.

### E. Intégration continue

`.github/workflows/ci.yml`, déclenché sur les pushs et PR vers `develop` et `main` :

- **backend** : `dotnet restore`, `dotnet build` (avertissements = erreurs), `dotnet test` contre un service PostgreSQL du runner (`services: postgres`, propre à la CI), contrôle `has-pending-model-changes`.
- **frontend** : `npm ci`, `ng build`, `ng test --watch=false`.

### F. Instructions de travail

- `CLAUDE.md` à la racine : résumé des règles et renvoi vers `docs/`.
- `README.md` racine : présentation, prérequis, démarrage local en 4 commandes.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Base injoignable au démarrage | L'API démarre ; `/api/health` renvoie 503 avec l'état « Unhealthy » |
| Chaîne de connexion absente | Échec immédiat au démarrage avec un message explicite (validation des options) |
| `ConnectionStrings:Tests` absente | Les tests unitaires passent ; les tests qui utilisent la base échouent avec un message indiquant la variable à définir |
| Compte de test sans droit `CREATEDB` | Échec de la fixture avec un message explicite |

## Tests attendus

- Services : `EntityBase` génère des identifiants non vides et ordonnés ; `HealthService` signale une base disponible sur la base de test.
- Contrôleurs : `GET /api/health` renvoie 200 contre un PostgreSQL de test ; une exception non gérée produit une `ApiResponse` 500 au format snake_case.
- Frontend : le test du composant racine est adapté à la nouvelle structure.

## Non-objectifs

- Aucune entité métier ni migration de contenu (fonctionnalité `contenu`).
- Pas d'authentification (fonctionnalité `mise-en-ligne`, ou plus tôt si besoin).
- Pas de déploiement ni de configuration de production (fonctionnalité `mise-en-ligne`).
- Pas de PWA (service worker) : ajoutée avec la consultation hors ligne.
- Le projet `Mcp` reste un squelette sans outil.

## Risques et limites connues

- La chaîne de connexion commentée reste lisible dans l'historique Git (`cc85b19`). La supprimer du code ne la retire pas de l'historique : **changer ce mot de passe s'il est encore utilisé**. Réécrire l'historique n'est pas prévu.
- Les tests créent et suppriment des bases sur l'instance PostgreSQL locale : le compte de test ne doit jamais être celui de la base de production. La fixture refuse une chaîne `Tests` identique à `Default`.
