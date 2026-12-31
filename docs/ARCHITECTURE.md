# Architecture

Ce document fixe la structure du code et les règles de dépendance. Les choix de stack eux-mêmes sont justifiés dans [`produit/dossier-technique.md`](produit/dossier-technique.md).

## Vue d'ensemble

```
            ┌──────────────┐          ┌──────────────┐
            │  Angular PWA │          │    Claude    │
            │  (apprenant, │          │ (connecteur  │
            │    admin)    │          │    MCP)      │
            └──────┬───────┘          └──────┬───────┘
                   │ HTTPS / JSON            │ MCP
                   │                  ┌──────▼───────┐
                   │                  │ Serveur MCP  │
                   │                  │   (C#)       │
                   │                  └──────┬───────┘
                   │ HTTPS / JSON            │ HTTPS / JSON (client de l'API)
            ┌──────▼─────────────────────────▼───────┐
            │            API ASP.NET Core             │
            │  règles métier, validation, doublons,   │
            │  journal des actions, FSRS, progression │
            └──────┬────────────────────────┬─────────┘
                   │ EF Core                │
            ┌──────▼───────┐         ┌──────▼───────┐
            │  PostgreSQL  │         │   Fichiers   │
            │              │         │  (images)    │
            └──────────────┘         └──────────────┘
```

**Règle d'or : seule l'API touche la base de données et les fichiers.** L'interface et le serveur MCP sont deux clients de l'API comme les autres. Une règle métier (statut « à vérifier », refus des doublons, journalisation) n'existe donc qu'à un seul endroit.

L'audio n'a pas de composant serveur : il est produit dans le navigateur (Web Speech API, enregistrements humains Wikimedia Commons). Le serveur ne stocke que le lien vers un enregistrement et le drapeau « prononciation à vérifier ».

## Structure du dépôt

```
EnglishBridge/
├── EnglishBridgeBackend/
│   ├── EnglishBridgeBackend.slnx
│   ├── Directory.Build.props        réglages communs (net10.0, nullable, avertissements = erreurs)
│   ├── Directory.Packages.props     versions NuGet centralisées
│   ├── src/
│   │   ├── EnglishBridge.Models/
│   │   ├── EnglishBridge.Entities/
│   │   ├── EnglishBridge.Api/
│   │   └── EnglishBridge.Mcp/
│   └── tests/
│       └── EnglishBridge.Tests/
├── EnglishBridge.Web/               application Angular (voir FRONTEND.md)
├── content/                         contenu du cours en JSON, versionné, prêt à importer
├── deploy/                          images, compose de production (api, mcp), exemple Nginx, scripts de base et de sauvegarde
├── docs/
├── .github/workflows/               CI
└── CLAUDE.md                        résumé des règles pour les sessions de travail avec Claude
```

## Projets backend

```
EnglishBridge.Models  ◄──────  EnglishBridge.Entities  ◄──────  EnglishBridge.Api
        ▲
        └────────────────────  EnglishBridge.Mcp
```

| Projet | Rôle | Dépend de |
| --- | --- | --- |
| `EnglishBridge.Models` | Ce qui circule sur le réseau : DTO de requête et de réponse, enveloppe `ApiResponse`, pagination, énumérations exposées par l'API | rien |
| `EnglishBridge.Entities` | Ce qui est stocké : entités, `EnglishBridgeDataContext`, configuration EF, migrations, données initiales, conversion entité → DTO | `Models` |
| `EnglishBridge.Api` | Ce qui est exposé et décidé : contrôleurs et services (toute la logique métier) | `Models`, `Entities` |
| `EnglishBridge.Mcp` | Le serveur MCP : outils exposés à l'IA, qui appellent l'API par HTTP | `Models` uniquement |

Interdits :

- `Models` ne référence aucun autre projet ni EF Core : c'est le contrat partagé avec le serveur MCP et le reflet des interfaces TypeScript du frontend.
- `Entities` ne contient **aucune logique métier** : des données, leur configuration et leur conversion en DTO.
- `Mcp` ne référence ni `Entities` ni `Api`. S'il a besoin d'une donnée, il appelle un endpoint.

### `EnglishBridge.Models`

```
EnglishBridge.Models/
├── ApiResponse.cs           ApiResponse, ApiResponse<T>
├── Pagination.cs            PageMeta, PaginatedResponse<T>
├── Enums/                   CefrLevel, ItemType, Skill, ContentStatus… (une énumération par fichier)
└── <Domaine>Models.cs       DTO regroupés par domaine fonctionnel : ContentModels.cs, ReviewModels.cs…
```

Suffixes : `…Dto` pour une réponse, `…Request` pour un corps de requête, `…Filter` pour des critères de recherche.

### `EnglishBridge.Entities`

```
EnglishBridge.Entities/
├── EnglishBridgeDataContext.cs   DbContext ; renseigne les colonnes d'audit et écrit audit_log dans SaveChangesAsync
├── Data/                         entités : Theme.cs, Item.cs, ReviewCard.cs… (+ EntityBase.cs)
├── Configurations/               une classe IEntityTypeConfiguration<T> par entité
├── Extensions/                   conversion entité → DTO (ToDto), requêtes réutilisables, normalisation du texte
├── Seeding/                      données initiales idempotentes (domaines, thèmes, paramètres)
└── Migrations/                   générées par dotnet ef, jamais modifiées à la main
```

### `EnglishBridge.Api`

```
EnglishBridge.Api/
├── Program.cs
├── appsettings.json
├── Controllers/
│   ├── ThemesController.cs
│   ├── ItemsController.cs
│   ├── ReviewController.cs
│   ├── AuthController.cs
│   ├── AdminContentController.cs      route /api/admin/content
│   └── …
├── Services/
│   ├── Interfaces/
│   │   ├── IContentService.cs
│   │   ├── IReviewService.cs
│   │   ├── IReviewSchedulerService.cs
│   │   ├── IAuthService.cs
│   │   ├── ICurrentUserService.cs
│   │   └── …
│   ├── ContentService.cs
│   ├── ReviewService.cs
│   ├── ReviewSchedulerService.cs      FSRS : calcul pur, sans base de données
│   ├── AuthService.cs                 connexion, émission des jetons JWT
│   ├── CurrentUserService.cs          utilisateur et acteur (User / Ai) de la requête en cours
│   └── …
└── Extensions/
    ├── ServiceCollectionExtensions.cs    enregistrement de tous les services, DbContext, JSON, authentification
    ├── ApplicationBuilderExtensions.cs   pipeline HTTP (erreurs, CORS, authentification, routes)
    ├── GlobalExceptionHandler.cs         exception non gérée → ApiResponse 500
    ├── ReminderWorker.cs                 tâche de fond : appelle IReminderService chaque minute (aucune règle métier)
    ├── ClaudeOptions.cs                  clé de l'API Anthropic (rédactions, conversations), lue dans la configuration
    ├── MediaOptions.cs                   dossier des images envoyées (volume englishbridge-media en production)
    └── EmailOptions.cs                   serveur SMTP des e-mails « mot de passe oublié », lu dans la configuration
```

Les appels à un service extérieur passent par une interface de `Services/Interfaces/` (`IPushSender`, `IWritingCorrector`, `IConversationPartner`, `IEmailService`) : les tests la remplacent par un faux, sans réseau. La correction des rédactions utilise le SDK Anthropic officiel (`ClaudeWritingCorrector`, sortie JSON structurée), de même que les conversations (`ClaudeConversationPartner`). Les e-mails partent par SMTP avec MailKit (`SmtpEmailService`).

Il n'y a **que deux dossiers de code métier** : `Controllers` et `Services`. Pas de dossier par thème technique (`Auth`, `Infrastructure`, `Persistence`…) : l'authentification, par exemple, se compose d'un `AuthController` et d'un `AuthService`, comme toute autre fonctionnalité. Le seul autre dossier, `Extensions`, contient le câblage de démarrage pour que `Program.cs` reste court ; il n'y a jamais de logique métier.

Les contrôleurs d'administration restent dans `Controllers`, préfixés `Admin` et routés sous `/api/admin/…`.

### `EnglishBridge.Mcp`

```
EnglishBridge.Mcp/
├── Program.cs        HTTP (par défaut) ou stdio (--stdio)
├── Tools/            outils MCP regroupés par domaine : CatalogTools, OrganisationTools, ItemTools…,
│                     plus les ressources (GuideResources) et les scénarios (WorkPrompts)
├── Guides/           charte-editoriale.md, embarquée dans l'assemblage et servie à l'IA
├── Services/
│   ├── Interfaces/   IEnglishBridgeApiClient.cs
│   └── EnglishBridgeApiClient.cs   client HTTP de l'API, appels sous /api/ai/*
└── Extensions/       câblage : options, jeton d'accès, enregistrement du serveur MCP
```

## Règles des services

- **Tout le métier est dans un service.** Un contrôleur valide la forme de la requête, appelle un service, renvoie son résultat : jamais d'accès au `DbContext` ni de règle dans un contrôleur.
- **Chaque service a son interface** dans `Services/Interfaces/` (`IContentService` → `ContentService`). Contrôleurs et services ne dépendent que des interfaces. Tous les services sont enregistrés dans `ServiceCollectionExtensions` (durée de vie `Scoped`, sauf service sans état ni dépendance `Scoped`).
- **Un service par domaine fonctionnel**, nommé `<Domaine>Service` d'après le [glossaire](GLOSSARY.md). Un service qui dépasse quelques centaines de lignes est découpé par sous-domaine (`ContentService`, `LessonService`, `ContentValidationService`).
- Un service peut en appeler un autre, toujours par son interface. Pas de dépendance circulaire.
- Les calculs purs (FSRS, notation d'un exercice, état d'acquisition) sont des services **sans accès à la base** : ils reçoivent leurs données en paramètre et l'heure par `TimeProvider`. Ils sont testés unitairement, sans conteneur.
- **Pas de couche « repository »** : le `DbContext` d'EF Core joue déjà ce rôle. Les requêtes réutilisées à plusieurs endroits deviennent des méthodes d'extension dans `Entities/Extensions/`.
- Les méthodes de service renvoient `ApiResponse<T>` (succès ou refus métier avec un code d'erreur stable) ; le contrôleur traduit en code HTTP.

## Séparation contenu / progression

| Contenu (ce qu'on apprend) | Progression (ce que j'ai appris) |
| --- | --- |
| domaines, thèmes, éléments, exemples, médias, mini-cours, exercices, tests | cartes de révision, réponses, sessions, résultats de tests, erreurs |
| enrichi par moi et par l'IA, soumis à validation | alimenté uniquement par mon activité |
| journalisé dans `audit_log` | jamais modifiable par l'IA |

Un apprenant futur aura sa propre progression sur un contenu partagé : toutes les tables de progression portent un identifiant d'utilisateur dès le départ.

## Environnements et déploiement

**PostgreSQL est toujours extérieur au projet** : il n'apparaît dans aucun fichier Docker Compose du dépôt.

| Environnement | PostgreSQL | Application |
| --- | --- | --- |
| Poste de développement | Instance déjà installée sur la machine | `dotnet run` (API), `ng serve` (frontend, avec proxy `/api`) |
| VPS | Conteneur PostgreSQL indépendant, déjà en place, géré hors de ce dépôt | `deploy/docker-compose.yml` : conteneurs `web` (site), `api` et `mcp` |
| CI GitHub Actions | Service PostgreSQL éphémère du runner (propre à la CI) | Compilation et tests |

- La connexion est toujours fournie par la variable `ConnectionStrings__Default` (ou `dotnet user-secrets` en local), jamais par un fichier versionné.
- Sur le VPS, les conteneurs rejoignent le réseau Docker du conteneur PostgreSQL existant (réseau déclaré `external` dans le compose) pour l'atteindre par son nom.
- **Trois conteneurs, trois sous-domaines** (site, API, MCP), mis à jour indépendamment. Le conteneur `web` (Nginx) sert le site Angular compilé : repli sur `index.html` pour les routes de l'application. L'adresse de l'API de production est fixée à la compilation (`environment.prod.ts`). L'API ne sert aucun fichier ; une route `/api` inconnue répond 404 en JSON.
- **CORS** : l'API autorise l'origine du site (`Cors:Origins`, dans `appsettings.Production.json` ; `/` final toléré) et l'en-tête `Authorization`. Aucun cookie : la session est le seul jeton JWT.
- **HTTPS** : le Nginx déjà installé sur le VPS sert de frontal (un bloc par sous-domaine) derrière Cloudflare en mode « Full (strict) ». Les ports des conteneurs ne sont publiés que sur `127.0.0.1`. Exemple : `deploy/nginx.conf.example`.
- **Adresse réelle** : Nginx rétablit l'adresse du visiteur depuis `CF-Connecting-IP` (plages Cloudflare seulement) et la transmet en `X-Forwarded-For`. L'API ne croit cet en-tête que s'il vient d'un réseau de confiance (`ReverseProxy:KnownNetworks`, par défaut boucle locale et réseaux privés) ; la limitation des connexions s'applique donc par visiteur.
- **Cache** (Nginx du conteneur `web`) : `index.html` est toujours revalidé ; scripts, styles et `media/` (noms à empreinte) sont gardés un an ; le reste un jour.
- **Sauvegardes** : `deploy/backup.sh`, hebdomadaire (cron), 8 conservées. Procédure complète : [`DEPLOIEMENT.md`](DEPLOIEMENT.md).

## Rôles

Inscription ouverte (spec `comptes`). Tout compte a le rôle `Learner` ; un administrateur a aussi `Admin`. ASP.NET Core Identity (sans ses cookies) gère comptes, mots de passe et verrouillage.

- **Jeton JWT, seule session** (spec `session-jwt`) : signé (HMAC-SHA256, clé `Jwt:SigningKey`), valable 2 jours, gardé par le frontend dans `localStorage` (« Rester connecté ») ou `sessionStorage`, et envoyé en `Authorization: Bearer`. Il porte l'identifiant, le nom, les rôles et le **tampon de sécurité** du compte ; l'API vérifie ce tampon à chaque requête (cache d'une minute, vidé à chaque changement) : changer de mot de passe, de rôle ou désactiver un compte invalide aussitôt ses jetons.
- **Renouvellement** : `POST /api/account/refresh`, appelé avec un jeton encore valide, en rend un nouveau ; le frontend le fait quand il reste moins d'un jour. `logout` change le tampon de sécurité, ce qui invalide le jeton. Pas de cookie ni de jeton de renouvellement.
- **Politiques** : `Learner` (consultation, apprentissage, compte), `Admin` (`/api/admin/*`), `Ai` (`/api/ai/*`), posées par `[Authorize(Policy = AuthPolicies.X)]`. Sans connexion : 401 `auth.unauthenticated` ; mauvais rôle : 403 `auth.forbidden`.
- **Premier administrateur** : e-mails de `Accounts:AdminEmails` (secrets ou environnement).
- Connexion et inscription : 10 tentatives par minute et par adresse IP (`Accounts:AuthAttemptsPerMinute`).

**Authentification de l'IA (depuis `serveur-mcp`)** :

- Le client MCP présente un jeton d'accès (`Mcp:AccessToken`) au serveur MCP en HTTP ; sans lui, le serveur refuse de démarrer.
- Le serveur MCP présente à l'API un jeton IA partagé (`Ai:Token` côté API, `Api:Token` côté MCP). Le schéma JWT confie une requête qui porte exactement ce jeton au schéma `Ai` (`AiAuthenticationHandler`) : elle a l'acteur `Ai` et le rôle `Ai`. Un jeton faux est refusé (401).
- L'IA n'utilise que `/api/ai/*` (politique `Ai`) ; administration, consultation et comptes lui répondent 403.
- En production, le serveur MCP est joignable en HTTPS sur son propre sous-domaine, avec ce jeton. Jetons révocables et OAuth (exigé par les connecteurs web de claude.ai et ChatGPT) viendront avec une fonctionnalité dédiée.

## Décisions d'architecture (ADR)

Une décision structurante (choix d'une bibliothèque, changement de règle de dépendance) est notée dans la spec qui l'introduit, puis reportée ici en une ligne.

| Date | Décision | Spec |
| --- | --- | --- |
| 2026-12-16 | Solution en 4 projets (Models, Entities, Api, Mcp) ; le MCP passe par l'API | fondations |
| 2026-12-16 | Dans l'API, uniquement `Controllers` et `Services` ; une interface par service ; pas de repository | fondations |
| 2026-12-16 | Tests d'intégration sur un vrai PostgreSQL (base de test temporaire sur l'instance existante), pas EF InMemory | fondations |
| 2026-12-17 | Pas de Nginx ; l'API sert le frontend compilé ; PostgreSQL hors de tout Docker Compose | fondations |
| 2026-12-17 | PostgreSQL 16 partout (local, VPS, CI) | fondations |
| 2026-12-18 | Le Nginx existant du VPS sert de frontal HTTPS ; le projet n'en ajoute pas ; déploiement manuel par `docker compose` | mise-en-ligne |
| 2026-12-18 | Site dans son propre conteneur (Nginx) ; trois sous-domaines (site, API, MCP) ; l'API ne sert plus le site | conteneur-frontend |
| 2026-12-17 | Serveur MCP avec le SDK officiel C#, HTTP authentifié + stdio ; routes `/api/ai/*` réservées à l'IA | serveur-mcp |
| 2026-12-17 | Tout ajout ou modification de l'IA passe « à vérifier » ; seul le propriétaire valide ou rejette | serveur-mcp |
| 2026-12-17 | Comptes : Identity + JWT (2 jours, en mémoire) + jeton de renouvellement en cookie `HttpOnly` à rotation ; politiques Learner / Admin / Ai | comptes |
| 2026-12-18 | Session : le JWT seul, gardé dans le navigateur ; plus de cookie ni de jeton de renouvellement | session-jwt |
| 2026-12-18 | FSRS-6 écrit dans le projet (portage de py-fsrs 6.3.4, vérifié contre ses valeurs de référence), sans dépendance NuGet ; file de session recalculée à chaque appel, sans table | revision-fsrs |
| 2026-12-17 | Frontend Angular en `NgModule` (un module par fonctionnalité, chargé à la demande), pas en standalone | fondations |
