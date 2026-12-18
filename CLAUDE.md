# EnglishBridge — instructions de travail

Plateforme personnelle d'apprentissage de l'anglais (A1 → C2) : API ASP.NET Core (.NET 10) + PostgreSQL, frontend Angular (PWA), serveur MCP pour l'enrichissement du contenu par l'IA.

## À lire avant de coder

- [`docs/README.md`](docs/README.md) : méthode de travail (spec → plan → branche → PR) et feuille de route.
- Conventions : [`ARCHITECTURE`](docs/ARCHITECTURE.md), [`BACKEND`](docs/BACKEND.md), [`DATABASE`](docs/DATABASE.md), [`FRONTEND`](docs/FRONTEND.md), [`TESTING`](docs/TESTING.md), [`GIT_WORKFLOW`](docs/GIT_WORKFLOW.md), [`GLOSSARY`](docs/GLOSSARY.md).
- Besoin produit : [`docs/produit/`](docs/produit/).

## Règles essentielles

- **Pas de code sans spec validée et plan** (`docs/specs/`, `docs/plans/`). Suivre le plan tâche par tâche et cocher les étapes.
- **Branches** : la base de travail est `develop`. Une branche `feature/<slug>` par fonctionnalité, nommée comme sa spec. Jamais de branche `claude/…`. Jamais de push sur `main`.
- **Commits** en Conventional Commits, en français : `feat(portée): résumé`.
- Code et identifiants en anglais ; documentation et interface en français. Utiliser les noms de [`GLOSSARY.md`](docs/GLOSSARY.md).
- Backend : projets `Models`, `Entities`, `Api`, `Mcp`. Dans l'API, **uniquement** `Controllers/` et `Services/` (interfaces dans `Services/Interfaces/`), plus `Extensions/` pour le câblage : pas de dossier `Auth`, `Infrastructure`, etc. Tout le métier est dans un service, chaque service a son interface.
- Seule l'API accède à la base ; le serveur MCP passe par l'API.
- Aucun secret dans le dépôt, même en commentaire.
- PostgreSQL est **toujours extérieur** au Docker Compose (installé en local, conteneur indépendant sur le VPS). En production, trois conteneurs sur trois sous-domaines : `web` (site Angular servi par Nginx), `api`, `mcp` ; le Nginx existant du VPS sert de frontal HTTPS. PostgreSQL 16.
- Frontend Angular en **`NgModule`** (pas de composants standalone) : `SharedModule`, un module par fonctionnalité chargé à la demande.
- TDD pour les règles du domaine et de l'API ; tests d'intégration sur PostgreSQL réel (base de test temporaire), pas EF InMemory.
- Une convention qui change est mise à jour dans `docs/` dans la même PR.

## Commandes

- Backend : `dotnet build EnglishBridgeBackend/EnglishBridgeBackend.slnx` ; tests : `dotnet test --solution EnglishBridgeBackend/EnglishBridgeBackend.slnx` (nécessite `ConnectionStrings__Tests`).
- Frontend (dans `EnglishBridge.Web/`) : `npx ng build`, `npx ng test --watch=false`, `npm start`.
- Démarrage local complet : voir [`README.md`](README.md). Déploiement sur le VPS (manuel) : [`docs/DEPLOIEMENT.md`](docs/DEPLOIEMENT.md).
