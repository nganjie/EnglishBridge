# EnglishBridge

Plateforme personnelle d'apprentissage de l'anglais, du niveau A1 au niveau C2 : API ASP.NET Core, base PostgreSQL, interface Angular et serveur MCP pour l'enrichissement du contenu par l'IA.

La méthode de travail, les conventions et la feuille de route sont dans [`docs/`](docs/README.md).

## Prérequis

- .NET SDK 10
- Node.js 22 et npm
- PostgreSQL 16, déjà installé sur la machine

## Démarrage local

**1. Créer la base** (une seule fois) : remplacer `<mot-de-passe>` dans le script, puis l'exécuter avec un compte administrateur PostgreSQL.

```bash
psql -U postgres -f EnglishBridgeBackend/scripts/create-local-database.sql
```

**2. Déclarer les connexions** (une seule fois). Elles restent hors du dépôt, dans les user-secrets de chaque projet.

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=englishbridge;Username=englishbridge;Password=<mot-de-passe>" --project EnglishBridgeBackend/src/EnglishBridge.Api
```

```bash
dotnet user-secrets set "ConnectionStrings:Tests" "Host=localhost;Database=postgres;Username=englishbridge;Password=<mot-de-passe>" --project EnglishBridgeBackend/tests/EnglishBridge.Tests
```

**3. Lancer l'API** (http://localhost:5224).

```bash
dotnet run --project EnglishBridgeBackend/src/EnglishBridge.Api --launch-profile http
```

**4. Lancer l'interface** (http://localhost:4200, les appels `/api` sont relayés vers l'API).

```bash
cd EnglishBridge.Web && npm install && npm start
```

La page d'accueil affiche « API : disponible » quand l'API et la base répondent.

## Tests

```bash
dotnet test --solution EnglishBridgeBackend/EnglishBridgeBackend.slnx
```

```bash
cd EnglishBridge.Web && npx ng test --watch=false
```

Les tests backend créent une base temporaire `englishbridge_test_<id>` sur l'instance locale, puis la suppriment.

## Structure

| Dossier | Contenu |
| --- | --- |
| `EnglishBridgeBackend/` | Solution .NET : `Models`, `Entities`, `Api`, `Mcp` et les tests ([architecture](docs/ARCHITECTURE.md)) |
| `EnglishBridge.Web/` | Application Angular ([conventions](docs/FRONTEND.md)) |
| `docs/` | Conventions, specs et plans |
