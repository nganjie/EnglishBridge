# Fondations du projet — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [x]`) à cocher au fur et à mesure.

**Objectif :** un socle qui compile, tourne en local (API + PostgreSQL + Angular) et est vérifié par la CI, structuré selon `docs/ARCHITECTURE.md`, sans aucune fonctionnalité métier.

**Architecture :** solution `EnglishBridgeBackend/EnglishBridgeBackend.slnx` en 4 projets (`Models`, `Entities`, `Api`, `Mcp`) + 1 projet de tests ; dans l'API, uniquement `Controllers/`, `Services/` (+ `Interfaces/`) et `Extensions/` ; frontend Angular en modules dans `EnglishBridge.Web/` ; PostgreSQL déjà installé sur le poste (hors Docker) ; CI GitHub Actions avec service PostgreSQL.

**Spec :** [`docs/specs/2026-12-16-fondations-design.md`](../specs/2026-12-16-fondations-design.md)

**Branche :** `feature/fondations` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core 10 (Npgsql) / xUnit + Shouldly / Angular 22 (zoneless, Vitest) / PostgreSQL 16.

## Écarts par rapport à la spec et au plan (constatés à l'implémentation)

1. **Tests .NET sur Microsoft.Testing.Platform** : xUnit v3 (4.x) n'est plus lancé par VSTest sur le SDK .NET 10. `global.json` à la racine active la nouvelle plateforme ; `Microsoft.NET.Test.Sdk` et `xunit.runner.visualstudio` sont retirés ; la commande devient `dotnet test --solution …`. `global.json` est à la racine du dépôt pour que les commandes fonctionnent depuis n'importe quel dossier.
2. **Icônes : `@lucide/angular`** au lieu de `lucide-angular`, qui ne supporte pas Angular 22. Les icônes sont des composants (`LucideCircleCheck`) listés dans `ICONS` de `SharedModule`.
3. **Règles d'analyse désactivées** : CA1000 (fabriques `ApiResponse<T>.Ok/Fail`, dans `.editorconfig`) et CA1707 dans `tests/` (noms `Méthode_Situation_Résultat`).
4. **`Extensions/JsonDefaults.cs`** : un seul réglage JSON appliqué aux contrôleurs et au gestionnaire d'erreurs.
5. **Tests ajoutés** : base injoignable → `health.database_unreachable` ; message d'exception masqué hors développement ; état « vérification » et bouton « Réessayer » côté frontend.
6. **Divers** : collection xUnit nommée `DatabaseTestGroup` (règle CA1711) ; `index.html` en `lang="fr"` ; `Microsoft.Extensions.Hosting` ajouté au projet `Mcp` pour son hôte.

## Contraintes globales

- Conventions : [BACKEND.md](../BACKEND.md), [DATABASE.md](../DATABASE.md), [FRONTEND.md](../FRONTEND.md), [TESTING.md](../TESTING.md), [GIT_WORKFLOW.md](../GIT_WORKFLOW.md).
- Déplacer les fichiers avec `git mv` pour conserver leur historique.
- Aucun secret dans un fichier versionné, même en exemple : les modèles ne contiennent que des marqueurs (`<mot-de-passe>`).
- PostgreSQL n'apparaît dans **aucun** fichier Docker Compose ; pas de Nginx.
- Versions NuGet déclarées **uniquement** dans `Directory.Packages.props` ; les `.csproj` n'ont pas d'attribut `Version`. Ajouter chaque package avec sa dernière version 10.x stable (ou 4.x pour Shouldly).
- Un commit par tâche, au format `type(portée): message` en français.

---

### Tâche 1 : Nettoyage du dépôt

**Fichiers :**
- Supprimer du suivi : `.vs/`
- Créer : `.gitignore`, `.editorconfig` (racine)

- [x] **Étape 1 :** `git rm -r --cached .vs`
- [x] **Étape 2 :** créer `.gitignore` racine :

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

- [x] **Étape 3 :** créer `.editorconfig` racine : UTF-8, LF, indentation 4 espaces pour `*.cs`, 2 pour `*.{ts,html,scss,json,yml}`, `csharp_style_namespace_declarations = file_scoped:warning`, `dotnet_style_qualification_for_*  = false`.
- [x] **Étape 4 :** vérification — `git status` ne montre plus `.vs/` ; commit `chore: retire les fichiers locaux de l'IDE et ajoute gitignore et editorconfig`.

---

### Tâche 2 : Restructuration de la solution backend

**Fichiers :**
- Conserver : le dossier `EnglishBridgeBackend/` et la solution `EnglishBridgeBackend.slnx` (D1)
- Déplacer : le projet `EnglishBridgeBackend/EnglishBridgeBackend/` → `EnglishBridgeBackend/src/EnglishBridge.Api/EnglishBridge.Api.csproj`
- Créer : `EnglishBridgeBackend/Directory.Build.props`, `EnglishBridgeBackend/Directory.Packages.props`
- Créer : `src/EnglishBridge.Models`, `src/EnglishBridge.Entities`, `src/EnglishBridge.Mcp`, `tests/EnglishBridge.Tests`
- Créer : dans `EnglishBridge.Api`, les dossiers `Controllers/`, `Services/Interfaces/`, `Extensions/`
- Supprimer : `EnglishBridgeBackend/.gitignore` (couvert par la racine), `WeatherForecast.cs`, `Controllers/WeatherForecastController.cs`, `EnglishBridgeBackend.http`, tout le dossier `Entities/` de l'ancien projet API (son contenu utile est repris dans les projets `Models` et `Entities` aux tâches 3 et 4)

**Interfaces :**
- Produit : la solution complète, utilisée par toutes les tâches suivantes.

- [x] **Étape 1 :** déplacement du projet avec `git mv`, puis renommer l'espace de noms racine `EnglishBridgeBackend` → `EnglishBridge.Api`.
- [x] **Étape 2 :** `Directory.Build.props` :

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

- [x] **Étape 3 :** `Directory.Packages.props` avec `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>` et les packages : `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `Microsoft.NET.Test.Sdk`, `xunit.v3`, `xunit.runner.visualstudio`, `Shouldly`. Retirer `Microsoft.EntityFrameworkCore.InMemory`, `NeinLinq`, `NeinLinq.EntityFrameworkCore` et `Microsoft.EntityFrameworkCore.Tools`.
- [x] **Étape 4 :** créer les projets (`dotnet new classlib` pour `Models` et `Entities`, `console` pour `Mcp`, `xunit3` pour `Tests`), retirer les `<TargetFramework>` et `Version` redondants, les ajouter à `EnglishBridgeBackend.slnx`, poser les références :
  - `Entities` → `Models`
  - `Api` → `Models`, `Entities`
  - `Mcp` → `Models`
  - `Tests` → `Api` (et donc `Entities`, `Models`)
- [x] **Étape 5 :** `Mcp/Program.cs` : hôte générique vide, avec un commentaire indiquant que les outils (`Tools/`) et le client de l'API (`Services/`) arrivent avec la fonctionnalité `serveur-mcp`.
- [x] **Étape 6 :** vérification — `dotnet build EnglishBridgeBackend/EnglishBridgeBackend.slnx` : 0 erreur, 0 avertissement. Commit `refactor(api): découpe la solution en projets Models, Entities, Api et Mcp`.

---

### Tâche 3 : `Models` — enveloppe de réponse

**Fichiers :**
- Créer : `src/EnglishBridge.Models/ApiResponse.cs`, `src/EnglishBridge.Models/Pagination.cs`, `src/EnglishBridge.Models/HealthModels.cs`

**Interfaces :**
- Produit :

```csharp
namespace EnglishBridge.Models;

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

public sealed record HealthDto(string Status, bool Database);
```

- [x] **Étape 1 :** écrire ces types (sans `[JsonPropertyName]` : la politique snake_case globale s'en charge). `ErrorCode` devient une **chaîne** stable plutôt qu'un entier, conformément à BACKEND.md. `Fail` sur `ApiResponse<T>` accepte `data` pour renvoyer l'élément existant en cas de doublon.
- [x] **Étape 2 :** ne pas reprendre `LookupDto`, `ClassroomLookupWithClasseDto`, `UserLookupDto`, `EntityAuditDto` (issus d'un autre projet).
- [x] **Étape 3 :** vérification — build vert. Commit `feat(api): enveloppe de réponse commune dans Models`.

---

### Tâche 4 : `Entities` — DbContext et entité de base (TDD)

**Fichiers :**
- Créer : `src/EnglishBridge.Entities/EnglishBridgeDataContext.cs`, `src/EnglishBridge.Entities/DesignTimeDbContextFactory.cs`, `src/EnglishBridge.Entities/Data/EntityBase.cs`
- Créer : dossiers `Configurations/`, `Extensions/`, `Seeding/` (`.gitkeep`) ; `Migrations/` sera créé par la première migration (fonctionnalité `contenu`)
- Créer : `tests/EnglishBridge.Tests/Services/EntityBaseTests.cs`

**Interfaces :**
- Produit : `EnglishBridgeDataContext`, `EntityBase`, utilisés par la tâche 5 et toutes les fonctionnalités.

```csharp
namespace EnglishBridge.Entities.Data;

public abstract class EntityBase
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
```

```csharp
namespace EnglishBridge.Entities;

public sealed class EnglishBridgeDataContext(DbContextOptions<EnglishBridgeDataContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(EnglishBridgeDataContext).Assembly);
}
```

- [x] **Étape 1 : test qui échoue** — `NewEntity_HasNonEmptyTimeOrderedId` (deux entités de test créées l'une après l'autre ont des identifiants non vides et croissants).
- [x] **Étape 2 : lancer — ÉCHEC.**
- [x] **Étape 3 : implémenter** `EntityBase`, `EnglishBridgeDataContext`, et `DesignTimeDbContextFactory` (lit la variable d'environnement `ConnectionStrings__Default`, applique `UseNpgsql` + `UseSnakeCaseNamingConvention`).
- [x] **Étape 4 : lancer — SUCCÈS.** Commit `feat(db): contexte de données et entité de base`.

Les colonnes d'audit (`created_at`, `created_by`…), la suppression logique et l'écriture de `audit_log` dans `SaveChangesAsync` arrivent avec la fonctionnalité `contenu`, là où elles servent.

---

### Tâche 5 : `Api` — démarrage, santé, erreurs (TDD)

**Fichiers :**
- Créer : `src/EnglishBridge.Api/Controllers/HealthController.cs`
- Créer : `src/EnglishBridge.Api/Services/Interfaces/IHealthService.cs`, `src/EnglishBridge.Api/Services/HealthService.cs`
- Créer : `src/EnglishBridge.Api/Extensions/ServiceCollectionExtensions.cs`, `.../Extensions/ApplicationBuilderExtensions.cs`, `.../Extensions/GlobalExceptionHandler.cs`, `.../Extensions/DatabaseOptions.cs`
- Modifier : `src/EnglishBridge.Api/Program.cs`, `appsettings.json`, `appsettings.Development.json`
- Créer : `tests/EnglishBridge.Tests/Fixtures/TestDatabaseFixture.cs`, `tests/EnglishBridge.Tests/Fixtures/ApiFactory.cs`, `tests/EnglishBridge.Tests/Services/HealthServiceTests.cs`, `tests/EnglishBridge.Tests/Controllers/HealthControllerTests.cs`, `tests/EnglishBridge.Tests/Controllers/ErrorHandlingTests.cs`

**Interfaces :**
- Produit : `IHealthService.CheckAsync(CancellationToken) : Task<ApiResponse<HealthDto>>`, `GET /api/health`, `ApiFactory` et `TestDatabaseFixture` réutilisés par toutes les fonctionnalités.

- [x] **Étape 1 : tests qui échouent.**
  - `TestDatabaseFixture` lit `ConnectionStrings:Tests` (variable d'environnement ou user-secrets du projet de tests), refuse une valeur identique à `ConnectionStrings:Default`, crée la base `englishbridge_test_<guid>`, applique `Database.MigrateAsync()` (sans effet tant qu'il n'y a pas de migration) puis supprime la base à la fin (`IAsyncLifetime`). Partagée par une collection xUnit. `ApiFactory : WebApplicationFactory<Program>` remplace `ConnectionStrings:Default` par celle de la base temporaire.
  - `HealthServiceTests.Check_WithReachableDatabase_ReturnsHealthy` : le service, construit sur un `EnglishBridgeDataContext` pointant vers la base temporaire, renvoie `success = true` et `database = true`.
  - `HealthControllerTests.Get_WithDatabase_Returns200` : `GET /api/health` → 200, `data.status = "healthy"`.
  - `ErrorHandlingTests.UnhandledException_ReturnsApiResponse500InSnakeCase` : un endpoint de test, ajouté uniquement dans la fabrique, lève une exception ; la réponse est 500, `success = false`, `error_code = "server.unexpected"`.
- [x] **Étape 2 : lancer — ÉCHEC attendu.**
- [x] **Étape 3 : implémenter.**

```csharp
// Services/HealthService.cs
public sealed class HealthService(EnglishBridgeDataContext db) : IHealthService
{
    public async Task<ApiResponse<HealthDto>> CheckAsync(CancellationToken ct)
    {
        var database = await db.Database.CanConnectAsync(ct);
        return database
            ? ApiResponse<HealthDto>.Ok(new HealthDto("healthy", true))
            : ApiResponse<HealthDto>.Fail("health.database_unreachable", data: new HealthDto("unhealthy", false));
    }
}
```

```csharp
// Controllers/HealthController.cs
[ApiController]
[Route("api/health")]
public sealed class HealthController(IHealthService healthService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<HealthDto>>> Get(CancellationToken ct)
    {
        var result = await healthService.CheckAsync(ct);
        return result.Success ? Ok(result) : StatusCode(StatusCodes.Status503ServiceUnavailable, result);
    }
}
```

```csharp
// Extensions/ServiceCollectionExtensions.cs (extrait)
public static IServiceCollection AddEnglishBridge(this IServiceCollection services, IConfiguration configuration)
{
    services.AddOptions<DatabaseOptions>()
        .Bind(configuration.GetSection("ConnectionStrings"))
        .Validate(o => !string.IsNullOrWhiteSpace(o.Default), "ConnectionStrings:Default est obligatoire.")
        .ValidateOnStart();

    services.AddDbContext<EnglishBridgeDataContext>((sp, o) => o
        .UseNpgsql(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default)
        .UseSnakeCaseNamingConvention());

    services.AddSingleton(TimeProvider.System);
    services.AddControllers().AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
    services.AddExceptionHandler<GlobalExceptionHandler>();
    services.AddProblemDetails();
    services.AddOpenApi();
    services.AddCors(o => o.AddDefaultPolicy(p => p
        .WithOrigins(configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader().AllowAnyMethod()));

    // Services métier : une ligne par interface
    services.AddScoped<IHealthService, HealthService>();

    return services;
}
```

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEnglishBridge(builder.Configuration);

var app = builder.Build();
app.UseEnglishBridge();     // ApplicationBuilderExtensions : erreurs, CORS, OpenAPI en dev, MapControllers
app.Run();

public partial class Program;   // pour WebApplicationFactory
```

  `GlobalExceptionHandler : IExceptionHandler` journalise l'exception et écrit `ApiResponse.Fail("server.unexpected")` en 500, avec le message de l'exception dans `error` **uniquement** en développement.
  `appsettings.Development.json` : `Cors:Origins = ["http://localhost:4200"]`, niveaux de log ; **pas** de chaîne de connexion.
- [x] **Étape 4 : lancer — SUCCÈS** (`dotnet test EnglishBridgeBackend/EnglishBridgeBackend.slnx`).
- [x] **Étape 5 : vérification.** Commit `feat(api): démarrage, santé et gestion globale des erreurs`.

---

### Tâche 6 : Environnement local (PostgreSQL existant)

**Fichiers :**
- Créer : `EnglishBridgeBackend/scripts/create-local-database.sql` (modèle à adapter, sans mot de passe réel)
- Modifier : `README.md` (tâche 9)

Aucun Docker Compose : l'API et les tests utilisent l'instance PostgreSQL déjà installée sur le poste.

- [x] **Étape 1 :** `create-local-database.sql` :

```sql
-- À exécuter une fois avec un compte administrateur PostgreSQL.
-- Remplacer <mot-de-passe> avant exécution ; ne jamais commiter la version remplie.
CREATE ROLE englishbridge LOGIN PASSWORD '<mot-de-passe>' CREATEDB;
CREATE DATABASE englishbridge OWNER englishbridge;
```

- [x] **Étape 2 :** `dotnet user-secrets init` sur `EnglishBridge.Api` et sur `EnglishBridge.Tests`, puis documenter dans le README :
  - API : `dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=englishbridge;Username=englishbridge;Password=<mot-de-passe>"`
  - Tests : `dotnet user-secrets set "ConnectionStrings:Tests" "Host=localhost;Database=postgres;Username=englishbridge;Password=<mot-de-passe>"` (base d'administration, utilisée seulement pour créer et supprimer les bases temporaires)
- [x] **Étape 3 : vérification** — `dotnet run --project EnglishBridgeBackend/src/EnglishBridge.Api`, `GET http://localhost:<port>/api/health` → 200 ; `dotnet test` vert ; aucune base `englishbridge_test_*` ne reste après les tests (`\l` dans `psql`). Commit `chore(db): script de création de la base locale`.

---

### Tâche 7 : Frontend — modules, structure, jetons

**Fichiers :**
- Conserver : le dossier `EnglishBridge.Web/` et le nom du projet dans `angular.json` et `package.json` (D1)
- Créer : `src/app/shared/shared-module.ts`, `src/app/core/api/health-service.ts`, `src/styles/_tokens.scss`, `src/styles/_breakpoints.scss`, `src/environments/environment.ts`, `proxy.conf.json`, dossiers `shared/ui/ features/ admin/` (`.gitkeep`)
- Modifier : `src/app/app-module.ts`, `src/app/app-routing-module.ts`, `src/app/app.ts`, `src/app/app.html`, `src/app/app.spec.ts`, `src/styles.scss`, `angular.json`

- [x] **Étape 1 :** garder `"standalone": false` dans les schematics de `angular.json` ; ajouter `"changeDetection": "OnPush"` aux schematics de composant.
- [x] **Étape 2 :** `npm install @angular/cdk lucide-angular`.
- [x] **Étape 3 :** modules :

```ts
// shared/shared-module.ts
@NgModule({
  declarations: [],            // briques de shared/ui, ajoutées au fil des fonctionnalités
  imports: [CommonModule, ReactiveFormsModule, LucideAngularModule.pick({ CircleCheck, CircleX })],
  exports: [CommonModule, ReactiveFormsModule, LucideAngularModule],
})
export class SharedModule {}
```

```ts
// app-module.ts
@NgModule({
  declarations: [App],
  imports: [BrowserModule, AppRoutingModule, SharedModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch()),
  ],
  bootstrap: [App],
})
export class AppModule {}
```

  `app-routing-module.ts` reste vide de routes pour l'instant ; les modules de fonctionnalité y seront ajoutés en `loadChildren`.
- [x] **Étape 4 :** `HealthService` (`core/api`, `providedIn: 'root'`) appelle `GET /api/health` ; `App` affiche « API : disponible / indisponible » avec une icône Lucide, via `toSignal`. Proxy `/api` → `http://localhost:<port de l'API>` déclaré dans `angular.json` (`serve.options.proxyConfig`).
- [x] **Étape 5 :** `_tokens.scss` et `_breakpoints.scss` repris de FRONTEND.md (partie 2), importés par `styles.scss` (`@use 'styles/tokens';`), reset minimal (`box-sizing`, marges, police, `letter-spacing: 0`, `overflow-wrap: anywhere` sur le texte).
- [x] **Étape 6 :** adapter `app.spec.ts` (`TestBed` avec `declarations: [App]`, `imports: [SharedModule]`, `provideHttpClientTesting()` ; vérifie l'affichage de l'état).
- [x] **Étape 7 : vérification** — `npx ng build` : 0 erreur ; `npx ng test --watch=false` : vert ; `npx ng serve` avec l'API lancée affiche « API : disponible » ; checklist « Vérification avant de terminer un écran » de FRONTEND.md passée (captures 360 px et 1280 px). Commit `refactor(web): pose la structure en modules et les jetons de design`.

---

### Tâche 8 : Intégration continue

**Fichiers :**
- Créer : `.github/workflows/ci.yml`

- [x] **Étape 1 :**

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
    services:
      postgres:                       # base éphémère propre à la CI, détruite après le job
        image: postgres:16            # même version qu'en local et sur le VPS (D7)
        env:
          POSTGRES_USER: ci
          POSTGRES_PASSWORD: ci
          POSTGRES_DB: postgres
        ports:
          - 5432:5432
        options: >-
          --health-cmd "pg_isready -U ci"
          --health-interval 5s
          --health-retries 10
    env:
      ConnectionStrings__Tests: Host=localhost;Database=postgres;Username=ci;Password=ci
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x
      - run: dotnet restore EnglishBridgeBackend/EnglishBridgeBackend.slnx
      - run: dotnet build EnglishBridgeBackend/EnglishBridgeBackend.slnx --no-restore -c Release
      - run: dotnet test EnglishBridgeBackend/EnglishBridgeBackend.slnx --no-build -c Release

  frontend:
    runs-on: ubuntu-latest
    defaults:
      run:
        working-directory: EnglishBridge.Web
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with:
          node-version: 22
          cache: npm
          cache-dependency-path: EnglishBridge.Web/package-lock.json
      - run: npm ci
      - run: npx ng build
      - run: npx ng test --watch=false
```

  Le contrôle `has-pending-model-changes` est ajouté dans la fonctionnalité `contenu`, avec la première migration.
- [x] **Étape 2 : vérification** — pousser `feature/fondations`, ouvrir la PR vers `develop` : les deux jobs sont verts. Commit `ci: compilation et tests du backend et du frontend`.

---

### Tâche 9 : `CLAUDE.md` et `README.md`

**Fichiers :**
- Créer : `CLAUDE.md`, `README.md` (racine)

- [x] **Étape 1 :** `README.md` : une phrase de présentation, prérequis (.NET 10, Node 22, PostgreSQL installé), démarrage local (script `create-local-database.sql`, `user-secrets`, `dotnet run`, `npm start`), lien vers `docs/README.md`.
- [x] **Étape 2 :** vérifier que `CLAUDE.md` (créé avec la documentation) est à jour avec les commandes réelles.
- [x] **Étape 3 :** commit `docs: README de démarrage`.

---

### Tâche 10 : Vérification finale

- [x] `dotnet build` : 0 avertissement ; `dotnet test` : 0 échec.
- [x] `npx ng build` : 0 erreur ; `npx ng test --watch=false` : vert.
- [x] Parcours manuel : base lancée → API lancée → `ng serve` → la page affiche « API : disponible » ; service PostgreSQL local arrêté → « indisponible » et `/api/health` en 503.
- [x] `git grep -i -E "password=|classroom|rabbit|weatherforecast"` ne renvoie rien d'inattendu.
- [x] Spec passée à `Implémentée`, ligne `fondations` de `docs/README.md` à jour, PR `feat(fondations): socle du projet` vers `develop`.
