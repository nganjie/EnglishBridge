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
├── backend/
│   ├── EnglishBridge.slnx
│   ├── Directory.Build.props        réglages communs (net10.0, nullable, warnings)
│   ├── Directory.Packages.props     versions NuGet centralisées
│   ├── src/
│   │   ├── EnglishBridge.Domain/
│   │   ├── EnglishBridge.Contracts/
│   │   ├── EnglishBridge.Api/
│   │   └── EnglishBridge.Mcp/
│   └── tests/
│       ├── EnglishBridge.Domain.Tests/
│       └── EnglishBridge.Api.Tests/
├── frontend/                        application Angular (voir FRONTEND.md)
├── content/                         contenu du cours en JSON, versionné, prêt à importer
├── deploy/                          docker-compose (dev, prod), Nginx
├── docs/
├── .github/workflows/               CI
└── CLAUDE.md                        résumé des règles pour les sessions de travail avec Claude
```

## Projets backend et dépendances

| Projet | Contient | Peut dépendre de |
| --- | --- | --- |
| `EnglishBridge.Domain` | Entités, énumérations, règles pures : FSRS, normalisation anti-doublon, calcul des états d'acquisition, ordre du parcours | rien (aucun package d'infrastructure) |
| `EnglishBridge.Contracts` | DTO de requête et de réponse, enveloppe `ApiResponse`, pagination | rien |
| `EnglishBridge.Api` | Contrôleurs, services par fonctionnalité, `DbContext`, migrations, authentification, journal des actions | `Domain`, `Contracts` |
| `EnglishBridge.Mcp` | Outils MCP, client HTTP typé de l'API | `Contracts` uniquement |

Interdits :

- `Domain` ne référence ni EF Core, ni ASP.NET Core, ni `Contracts`. Les annotations de mapping se font en configuration EF dans `Api` (`IEntityTypeConfiguration<T>`), pas par attributs sur les entités.
- `Mcp` ne référence ni `Api`, ni `Domain`, ni EF Core. S'il a besoin d'une donnée, il appelle un endpoint.
- Aucune logique métier dans les contrôleurs : ils valident la forme, appellent un service, renvoient le résultat.

Pourquoi `Contracts` est séparé : l'API et le serveur MCP échangent les mêmes DTO. Un changement de forme casse la compilation des deux côtés au lieu de casser l'IA en production.

## Organisation interne de l'API : par fonctionnalité

```
EnglishBridge.Api/
├── Program.cs
├── Infrastructure/
│   ├── Persistence/        AppDbContext, configurations EF, intercepteur d'audit
│   ├── Migrations/
│   ├── Auth/
│   └── Errors/             gestion globale des exceptions → ApiResponse
└── Features/
    ├── Content/            ContentController, ContentService, …
    ├── Review/
    ├── Sessions/
    ├── Tests/
    ├── Progress/
    └── Admin/
```

Un dossier par fonctionnalité regroupe contrôleur, service et code propre à cette fonctionnalité. On ajoute une interface (`IContentService`) seulement quand il existe une raison concrète (substitution en test, plusieurs implémentations), pas par réflexe.

## Séparation contenu / progression

| Contenu (ce qu'on apprend) | Progression (ce que j'ai appris) |
| --- | --- |
| domaines, thèmes, éléments, exemples, médias, mini-cours, exercices, tests | cartes de révision, réponses, sessions, résultats de tests, erreurs |
| enrichi par moi et par l'IA, soumis à validation | alimenté uniquement par mon activité |
| journalisé dans `audit_log` | jamais modifiable par l'IA |

Un apprenant futur aura sa propre progression sur un contenu partagé : toutes les tables de progression portent un identifiant d'utilisateur dès le départ.

## Rôles

Deux rôles distincts dès la V1, même s'ils sont portés par le même compte : `Learner` et `Admin`. Le serveur MCP s'authentifie avec un jeton dédié et révocable, associé à l'acteur `Ai`. Les endpoints `/api/admin/*` refusent tout autre rôle que `Admin`, y compris le serveur MCP.

## Décisions d'architecture (ADR)

Une décision structurante (choix d'une bibliothèque, changement de règle de dépendance) est notée dans la spec qui l'introduit, puis reportée ici en une ligne.

| Date | Décision | Spec |
| --- | --- | --- |
| 2026-12-16 | Solution en 4 projets (Domain, Contracts, Api, Mcp) ; le MCP passe par l'API | fondations |
| 2026-12-16 | Tests d'intégration sur un vrai PostgreSQL (Testcontainers), pas EF InMemory | fondations |
