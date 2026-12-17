# Fondations du projet — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** un socle qui compile, tourne en local (API + PostgreSQL + Angular) et est vérifié par la CI, structuré selon `docs/ARCHITECTURE.md`, sans aucune fonctionnalité métier.

**Architecture :** solution `backend/EnglishBridge.slnx` en 4 projets (`Domain`, `Contracts`, `Api`, `Mcp`) + 2 projets de tests ; frontend Angular standalone dans `frontend/` ; PostgreSQL local par Docker Compose ; CI GitHub Actions.

**Spec :** [`docs/specs/2026-12-16-fondations-design.md`](../specs/2026-12-16-fondations-design.md)

**Branche :** `feature/fondations` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core 10 (Npgsql) / xUnit + Shouldly + Testcontainers / Angular 22 (zoneless, Vitest) / PostgreSQL 17.

## Écarts par rapport à la spec

1. *Aucun pour l'instant.* Si D1 ou D2 sont refusées, les tâches 2 et 8 s'adaptent : les chemins `backend/` et `frontend/` redeviennent `EnglishBridgeBackend/` et `EnglishBridge.Web/`, et l'étape « passage en standalone » de la tâche 8 est retirée.

## Contraintes globales

- Conventions : [BACKEND.md](../BACKEND.md), [DATABASE.md](../DATABASE.md), [FRONTEND.md](../FRONTEND.md), [TESTING.md](../TESTING.md), [GIT_WORKFLOW.md](../GIT_WORKFLOW.md).
- Déplacer les fichiers avec `git mv` pour conserver leur historique.
- Aucun secret dans un fichier versionné, même en exemple : `.env.example` ne contient que des valeurs factices évidentes.
- Versions NuGet déclarées **uniquement** dans `Directory.Packages.props` ; les `.csproj` n'ont pas d'attribut `Version`. Ajouter chaque package avec sa dernière version 10.x stable (ou 4.x pour Testcontainers et Shouldly).
- Un commit par tâche, au format `type(portée): message` en français.

---

### Tâche 1 : Nettoyage du dépôt

**Fichiers :**
- Supprimer du suivi : `.vs/`
- Créer : `.gitignore`, `.editorconfig` (racine)

- [ ] **Étape 1 :** `git rm -r --cached .vs`
- [ ] **Étape 2 :** créer `.gitignore` racine :

```gitignore
# IDE
.vs/
.vscode/*
!.vscode/extensions.json
.idea/
*.user

# .NET
bin/
obj/
TestResults/

# Node / Angular
node_modules/
dist/
.angular/

# Environnement
.env
*.local.json
```

- [ ] **Étape 3 :** créer `.editorconfig` racine : UTF-8, LF, indentation 4 espaces pour `*.cs`, 2 pour `*.{ts,html,scss,json,yml}`, `csharp_style_namespace_declarations = file_scoped:warning`, `dotnet_style_qualification_for_*  = false`.
- [ ] **Étape 4 :** vérification — `git status` ne montre plus `.vs/` ; commit `chore: retire les fichiers locaux de l'IDE et ajoute gitignore et editorconfig`.

---

### Tâche 2 : Restructuration de la solution backend

**Fichiers :**
- Renommer : `EnglishBridgeBackend/` → `backend/`, `EnglishBridgeBackend.slnx` → `EnglishBridge.slnx`, projet → `src/EnglishBridge.Api/EnglishBridge.Api.csproj`
- Créer : `backend/Directory.Build.props`, `backend/Directory.Packages.props`
- Créer : `src/EnglishBridge.Domain`, `src/EnglishBridge.Contracts`, `src/EnglishBridge.Mcp`, `tests/EnglishBridge.Domain.Tests`, `tests/EnglishBridge.Api.Tests`
- Supprimer : `backend/.gitignore` (couvert par la racine), `WeatherForecast.cs`, `Controllers/WeatherForecastController.cs`, `EnglishBridgeBackend.http`, `Entities/AppConfiguration.cs`, `Entities/ConnectionStringProvider.cs`

**Interfaces :**
- Produit : la solution complète, utilisée par toutes les tâches suivantes.

- [ ] **Étape 1 :** déplacements avec `git mv`, puis renommer l'espace de noms racine `EnglishBridgeBackend` → `EnglishBridge.Api`.
- [ ] **Étape 2 :** `Directory.Build.props` :

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <Version>0.1.0</Version>
  </PropertyGroup>
</Project>
```

- [ ] **Étape 3 :** `Directory.Packages.props` avec `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>` et les packages : `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `Microsoft.NET.Test.Sdk`, `xunit.v3`, `xunit.runner.visualstudio`, `Shouldly`, `Testcontainers.PostgreSql`. Retirer `Microsoft.EntityFrameworkCore.InMemory`, `NeinLinq`, `NeinLinq.EntityFrameworkCore` et `Microsoft.EntityFrameworkCore.Tools`.
- [ ] **Étape 4 :** créer les projets (`dotnet new classlib`, `console`, `xunit3`), retirer les `<TargetFramework>` et `Version` redondants, les ajouter à `EnglishBridge.slnx`, poser les références :
  - `Api` → `Domain`, `Contracts`
  - `Mcp` → `Contracts`
  - `Domain.Tests` → `Domain`
  - `Api.Tests` → `Api`
- [ ] **Étape 5 :** `Mcp/Program.cs` minimal (`Console.WriteLine` remplacé par un hôte générique vide) avec un commentaire indiquant que les outils arrivent avec la fonctionnalité `serveur-mcp`.
- [ ] **Étape 6 :** vérification — `dotnet build backend/EnglishBridge.slnx` : 0 erreur, 0 avertissement. Commit `refactor(api): découpe la solution en projets Domain, Contracts, Api et Mcp`.

---

### Tâche 3 : `Contracts` — enveloppe de réponse

**Fichiers :**
- Créer : `src/EnglishBridge.Contracts/ApiResponse.cs`, `src/EnglishBridge.Contracts/Pagination.cs`
- Supprimer : `src/EnglishBridge.Api/Entities/ApiResponse.cs`

**Interfaces :**
- Produit :

```csharp
namespace EnglishBridge.Contracts;

public class ApiResponse
{
    public bool Success { get; init; }
    public string? ErrorCode { get; init; }     // code stable, ex. "content.duplicate"
    public string? Error { get; init; }         // message technique, pour le débogage
    public string? Message { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; init; }

    public static ApiResponse Ok(string? message = null);
    public static ApiResponse Fail(string errorCode, string? error = null, object? details = null);
}

public sealed class ApiResponse<T> : ApiResponse
{
    public T? Data { get; init; }
    public static ApiResponse<T> Ok(T data, string? message = null);
    public static new ApiResponse<T> Fail(string errorCode, string? error = null, object? details = null, T? data = default);
}

public sealed record PageMeta(int Offset, int Limit, int Total);
public sealed record PaginatedResponse<T>(PageMeta Meta, IReadOnlyList<T> Data);
```

- [ ] **Étape 1 :** écrire ces types (sans `[JsonPropertyName]` : la politique snake_case globale s'en charge). `ErrorCode` devient une **chaîne** stable plutôt qu'un entier, conformément à BACKEND.md. `Fail` sur `ApiResponse<T>` accepte `data` pour renvoyer l'élément existant en cas de doublon.
- [ ] **Étape 2 :** supprimer `LookupDto`, `ClassroomLookupWithClasseDto`, `UserLookupDto`, `EntityAuditDto` (repris d'un autre projet).
- [ ] **Étape 3 :** vérification — build vert. Commit `feat(api): enveloppe de réponse commune dans Contracts`.

---

### Tâche 4 : `Api` — démarrage, base de données, santé, erreurs (TDD)

**Fichiers :**
- Créer : `src/EnglishBridge.Api/Infrastructure/Persistence/AppDbContext.cs`, `.../DesignTimeDbContextFactory.cs`, `.../Errors/GlobalExceptionHandler.cs`, `.../DatabaseOptions.cs`
- Modifier : `src/EnglishBridge.Api/Program.cs`, `appsettings.json`, `appsettings.Development.json`
- Supprimer : `Entities/EnglishBridgeDataContext.cs`
- Créer : `tests/EnglishBridge.Api.Tests/ApiFactory.cs`, `tests/EnglishBridge.Api.Tests/HealthTests.cs`, `tests/EnglishBridge.Api.Tests/ErrorHandlingTests.cs`

**Interfaces :**
- Produit : `AppDbContext`, `ApiFactory` (fabrique de tests avec PostgreSQL Testcontainers), `GET /api/health`.

- [ ] **Étape 1 : tests qui échouent.** `ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime` démarre un `PostgreSqlContainer` (image `postgres:17`) et remplace `ConnectionStrings:Default`. Tests :
  - `Health_WithDatabase_Returns200` : `GET /api/health` → 200.
  - `UnhandledException_ReturnsApiResponse500InSnakeCase` : un endpoint de test, ajouté uniquement dans la fabrique, lève une exception ; la réponse est 500, `success` vaut `false`, `error_code` vaut `"server.unexpected"`.
- [ ] **Étape 2 : lancer — ÉCHEC attendu.**
- [ ] **Étape 3 : implémenter.**

```csharp
// AppDbContext.cs
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
```

```csharp
// Program.cs (extrait)
builder.Services.AddOptions<DatabaseOptions>()
    .Bind(builder.Configuration.GetSection("ConnectionStrings"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Default), "ConnectionStrings:Default est obligatoire.")
    .ValidateOnStart();

builder.Services.AddDbContext<AppDbContext>((sp, o) => o
    .UseNpgsql(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default)
    .UseSnakeCaseNamingConvention());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader().AllowAnyMethod()));

// ...
app.UseExceptionHandler();
app.UseCors();
app.MapHealthChecks("/api/health");
app.MapControllers();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

public partial class Program;   // pour WebApplicationFactory
```

  `GlobalExceptionHandler : IExceptionHandler` journalise l'exception et écrit `ApiResponse.Fail("server.unexpected")` en 500, avec le message de l'exception dans `error` **uniquement** en développement.
  `DesignTimeDbContextFactory` lit la variable d'environnement `ConnectionStrings__Default` pour `dotnet ef`.
  `appsettings.Development.json` : `Cors:Origins = ["http://localhost:4200"]`, niveaux de log ; **pas** de chaîne de connexion.
- [ ] **Étape 4 : lancer — SUCCÈS** (`dotnet test backend/EnglishBridge.slnx`).
- [ ] **Étape 5 : vérification.** Commit `feat(api): démarrage avec PostgreSQL, santé et gestion globale des erreurs`.

---

### Tâche 5 : `Domain` et test témoin

**Fichiers :**
- Créer : `src/EnglishBridge.Domain/Common/Entity.cs`, `tests/EnglishBridge.Domain.Tests/EntityTests.cs`

**Interfaces :**
- Produit : classe de base des entités, utilisée dès la fonctionnalité `contenu`.

```csharp
namespace EnglishBridge.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
```

- [ ] **Étape 1 : test qui échoue** — `NewEntity_HasNonEmptyTimeOrderedId` (deux entités créées l'une après l'autre ont des identifiants non vides et croissants).
- [ ] **Étape 2 : lancer — ÉCHEC.**
- [ ] **Étape 3 : implémenter.**
- [ ] **Étape 4 : lancer — SUCCÈS.** Commit `feat(domain): classe de base des entités`.

Les colonnes d'audit (`created_at`, `created_by`…) et la suppression logique arrivent avec l'intercepteur d'audit de la fonctionnalité `contenu`, là où elles servent.

---

### Tâche 6 : Environnement local

**Fichiers :**
- Créer : `deploy/docker-compose.dev.yml`, `.env.example`

- [ ] **Étape 1 :** `docker-compose.dev.yml` :

```yaml
services:
  db:
    image: postgres:17
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "5432:5432"
    volumes:
      - db-data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ${POSTGRES_USER} -d ${POSTGRES_DB}"]
      interval: 5s
      retries: 10
volumes:
  db-data:
```

- [ ] **Étape 2 :** `.env.example` avec `POSTGRES_DB=englishbridge`, `POSTGRES_USER=englishbridge`, `POSTGRES_PASSWORD=change-me`.
- [ ] **Étape 3 :** `dotnet user-secrets init` sur `Api`, puis documenter dans le README la commande `dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=englishbridge;Username=englishbridge;Password=<ton mot de passe>"`.
- [ ] **Étape 4 : vérification** — `docker compose -f deploy/docker-compose.dev.yml --env-file .env up -d`, `dotnet run --project backend/src/EnglishBridge.Api`, `GET http://localhost:<port>/api/health` → 200. Commit `chore(deploy): base PostgreSQL locale avec Docker Compose`.

---

### Tâche 7 : Frontend — renommage, standalone, structure, jetons

**Fichiers :**
- Renommer : `EnglishBridge.Web/` → `frontend/` (nom du projet dans `angular.json` et `package.json` : `englishbridge-web`)
- Supprimer : `src/app/app-module.ts`, `src/app/app-routing-module.ts`
- Créer : `src/app/app.config.ts`, `src/app/app.routes.ts`, `src/app/core/api/health.service.ts`, `src/styles/_tokens.scss`, `src/environments/environment.ts`, `proxy.conf.json`, dossiers `core/ shared/ui/ features/ admin/` (`.gitkeep`)
- Modifier : `src/main.ts`, `src/app/app.ts`, `src/app/app.html`, `src/app/app.spec.ts`, `src/styles.scss`, `angular.json`

- [ ] **Étape 1 :** `git mv EnglishBridge.Web frontend` ; retirer `"standalone": false` des schematics de `angular.json` ; ajouter `"changeDetection": "OnPush"` aux schematics de composant.
- [ ] **Étape 2 :** passage en standalone :

```ts
// app.config.ts
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withFetch()),
  ],
};
```

```ts
// main.ts
bootstrapApplication(App, appConfig).catch((err) => console.error(err));
```

- [ ] **Étape 3 :** `HealthService` (`core/api`) appelle `GET /api/health` ; `App` affiche « API : disponible / indisponible » via `toSignal`. Proxy `/api` → `http://localhost:<port de l'API>` déclaré dans `angular.json` (`serve.options.proxyConfig`).
- [ ] **Étape 4 :** `_tokens.scss` et `_breakpoints.scss` repris de FRONTEND.md (partie 2), importés par `styles.scss` (`@use 'styles/tokens';`), reset minimal (`box-sizing`, marges, police, `letter-spacing: 0`, `overflow-wrap: anywhere` sur le texte).
- [ ] **Étape 4 bis :** `npm install @angular/cdk lucide-angular` ; la page provisoire utilise une icône Lucide pour l'état de l'API (preuve que la bibliothèque est branchée).
- [ ] **Étape 5 :** adapter `app.spec.ts` (HttpClient de test, vérifie l'affichage de l'état).
- [ ] **Étape 6 : vérification** — `npx ng build` : 0 erreur ; `npx ng test --watch=false` : vert ; `npx ng serve` avec l'API lancée affiche « API : disponible » ; checklist « Vérification avant de terminer un écran » de FRONTEND.md passée (captures 360 px et 1280 px). Commit `refactor(web): passe en composants standalone et pose la structure`.

---

### Tâche 8 : Intégration continue

**Fichiers :**
- Créer : `.github/workflows/ci.yml`

- [ ] **Étape 1 :**

```yaml
name: CI
on:
  push:
    branches: [develop, main]
  pull_request:
    branches: [develop, main]

jobs:
  backend:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x
      - run: dotnet restore backend/EnglishBridge.slnx
      - run: dotnet build backend/EnglishBridge.slnx --no-restore -c Release
      - run: dotnet test backend/EnglishBridge.slnx --no-build -c Release

  frontend:
    runs-on: ubuntu-latest
    defaults:
      run:
        working-directory: frontend
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with:
          node-version: 22
          cache: npm
          cache-dependency-path: frontend/package-lock.json
      - run: npm ci
      - run: npx ng build
      - run: npx ng test --watch=false
```

  Le contrôle `has-pending-model-changes` est ajouté dans la fonctionnalité `contenu`, avec la première migration.
- [ ] **Étape 2 : vérification** — pousser `feature/fondations`, ouvrir la PR vers `develop` : les deux jobs sont verts. Commit `ci: compilation et tests du backend et du frontend`.

---

### Tâche 9 : `CLAUDE.md` et `README.md`

**Fichiers :**
- Créer : `CLAUDE.md`, `README.md` (racine)

- [ ] **Étape 1 :** `README.md` : une phrase de présentation, prérequis (.NET 10, Node 22, Docker), démarrage local (copier `.env.example`, `docker compose up`, `user-secrets`, `dotnet run`, `npm start`), lien vers `docs/README.md`.
- [ ] **Étape 2 :** vérifier que `CLAUDE.md` (créé avec la documentation) est à jour avec les commandes réelles.
- [ ] **Étape 3 :** commit `docs: README de démarrage`.

---

### Tâche 10 : Vérification finale

- [ ] `dotnet build` : 0 avertissement ; `dotnet test` : 0 échec.
- [ ] `npx ng build` : 0 erreur ; `npx ng test --watch=false` : vert.
- [ ] Parcours manuel : base lancée → API lancée → `ng serve` → la page affiche « API : disponible » ; base arrêtée → « indisponible » et `/api/health` en 503.
- [ ] `git grep -i -E "password=|classroom|rabbit|weatherforecast"` ne renvoie rien d'inattendu.
- [ ] Spec passée à `Implémentée`, ligne `fondations` de `docs/README.md` à jour, PR `feat(fondations): socle du projet` vers `develop`.
