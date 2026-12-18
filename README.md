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

**3. Déclarer la clé des jetons et le premier administrateur** (une seule fois). La clé signe les jetons d'accès (32 octets au moins, par exemple `openssl rand -base64 32`) ; le compte dont l'e-mail est déclaré reçoit le rôle Admin à son inscription, ou au démarrage de l'API s'il existe déjà.

```bash
dotnet user-secrets set "Jwt:SigningKey" "<clé-aléatoire>" --project EnglishBridgeBackend/src/EnglishBridge.Api
```

```bash
dotnet user-secrets set "Accounts:AdminEmails:0" "<ton-e-mail>" --project EnglishBridgeBackend/src/EnglishBridge.Api
```

Sans clé, l'API refuse de démarrer.

**4. Lancer l'API** (http://localhost:5224).

```bash
dotnet run --project EnglishBridgeBackend/src/EnglishBridge.Api --launch-profile http
```

**5. Lancer l'interface** (http://localhost:4200, les appels `/api` sont relayés vers l'API).

```bash
cd EnglishBridge.Web && npm install && npm start
```

L'interface s'ouvre sur la connexion : crée ton compte avec l'e-mail déclaré à l'étape 3 pour avoir l'administration.

## Serveur MCP (contenu par l'IA)

Le serveur MCP permet à une IA compatible MCP (Claude Code, Claude Desktop, MCP Inspector…) de gérer le contenu. Il appelle l'API ; tout ce qu'il ajoute ou modifie passe « à vérifier » dans l'écran d'administration **À valider**.

**1. Choisir deux jetons** (une seule fois), par exemple avec `openssl rand -hex 32` : un jeton IA, que l'API et le serveur MCP partagent, et un jeton d'accès au serveur MCP, que le client présente. Ils restent dans les user-secrets, jamais dans le dépôt.

```bash
dotnet user-secrets set "Ai:Token" "<jeton-ia>" --project EnglishBridgeBackend/src/EnglishBridge.Api
```

```bash
dotnet user-secrets set "Api:Token" "<jeton-ia>" --project EnglishBridgeBackend/src/EnglishBridge.Mcp
```

```bash
dotnet user-secrets set "Mcp:AccessToken" "<jeton-acces-mcp>" --project EnglishBridgeBackend/src/EnglishBridge.Mcp
```

**2. Lancer le serveur MCP** en HTTP (http://localhost:5280/mcp), l'API étant démarrée.

```bash
dotnet run --project EnglishBridgeBackend/src/EnglishBridge.Mcp --launch-profile http
```

**3. Brancher un client.** Par exemple Claude Code :

```bash
claude mcp add --transport http englishbridge http://localhost:5280/mcp --header "Authorization: Bearer <jeton-acces-mcp>"
```

Un client qui lance lui-même le serveur peut utiliser le mode stdio (commande `dotnet run --project EnglishBridgeBackend/src/EnglishBridge.Mcp -- --stdio`) : le jeton d'accès n'y est pas demandé, puisque seul ce client y a accès. Les connecteurs web (claude.ai, ChatGPT) demandent OAuth : ils viendront avec une fonctionnalité dédiée.

## Tests

```bash
dotnet test --solution EnglishBridgeBackend/EnglishBridgeBackend.slnx
```

```bash
cd EnglishBridge.Web && npx ng test --watch=false
```

Les tests backend créent une base temporaire `englishbridge_test_<id>` sur l'instance locale, puis la suppriment.

## Mise en ligne

Le déploiement sur le VPS (Docker, Nginx de l'hôte, PostgreSQL existant, sauvegardes hebdomadaires) se fait à la main : voir [`docs/DEPLOIEMENT.md`](docs/DEPLOIEMENT.md).

## Structure

| Dossier | Contenu |
| --- | --- |
| `EnglishBridgeBackend/` | Solution .NET : `Models`, `Entities`, `Api`, `Mcp` et les tests ([architecture](docs/ARCHITECTURE.md)) |
| `EnglishBridge.Web/` | Application Angular ([conventions](docs/FRONTEND.md)) |
| `deploy/` | Images Docker, compose de production, exemple Nginx, scripts de base et de sauvegarde |
| `docs/` | Conventions, specs et plans |
