# Serveur MCP et file de validation — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** une IA compatible MCP, authentifiée, gère le contenu par des outils qui appellent des routes `/api/ai/*` réservées à l'acteur `Ai` ; ce qu'elle ajoute ou modifie arrive « à vérifier », et je le valide ou le rejette dans une file de validation.

**Architecture :** identité de l'IA dans `CurrentUserService` (jeton partagé) et filtres d'acteur dans `Api/Extensions` ; `AiController` réutilise les services existants plus `IAiContentService` ; `IReviewService` + `AdminReviewController` pour la file ; `EnglishBridge.Mcp` devient une application ASP.NET Core (SDK `ModelContextProtocol.AspNetCore`) avec `Tools/`, `Services/` (client HTTP de l'API) et `Extensions/` ; écran `review` dans `AdminModule`.

**Spec :** [`docs/specs/2026-12-17-serveur-mcp-design.md`](../specs/2026-12-17-serveur-mcp-design.md)

**Branche :** `feature/serveur-mcp` (depuis `develop`)

**Stack concernée :** .NET 10 / SDK MCP C# 2.4 / xUnit + Shouldly / Angular 22 (NgModule) / PostgreSQL 16.

**Blocs :** 1 = tâches 1 à 5 (API), 2 = tâches 6 à 8 (serveur MCP), 3 = tâches 9 et 10 (file de validation, vérification, PR). Chaque bloc se termine commité et poussé.

## Contraintes globales

- Conventions : [ARCHITECTURE.md](../ARCHITECTURE.md), [BACKEND.md](../BACKEND.md), [FRONTEND.md](../FRONTEND.md), [TESTING.md](../TESTING.md).
- TDD pour les services et l'autorisation : test d'intégration sur base réelle d'abord, puis implémentation.
- Aucun jeton dans le dépôt : `Ai:Token`, `Api:Token` et `Mcp:AccessToken` viennent de `dotnet user-secrets` ou des variables d'environnement. Les tests génèrent les leurs.
- Aucune règle métier dans le serveur MCP.
- Un commit par tâche, `feat(serveur-mcp): …` en français.

---

## Bloc 1 — API

### Tâche 1 : Identité de l'IA et filtres d'acteur

**Fichiers :**
- Modifier : `Api/Services/CurrentUserService.cs`, `Api/Extensions/ServiceCollectionExtensions.cs`, `Api/Extensions/HostExtensions.cs` (ou pipeline), tous les `Admin*Controller`
- Créer : `Api/Extensions/AiOnlyAttribute.cs`, `Api/Extensions/OwnerOnlyAttribute.cs`, `Api/Extensions/AiTokenMiddleware.cs` (refus d'un jeton faux), `Models/Common/AuthErrorCodes.cs` (`auth.invalid_token`, `auth.forbidden`)
- Tests : `Controllers/AiAuthorizationTests.cs`

- [x] **Étape 1 :** tests : jeton valide → acteur `Ai` (élément créé `pending_review` / `ai`) ; jeton faux → 401 ; pas de jeton → propriétaire ; IA sur `/api/admin/items` → 403 ; propriétaire sur `/api/ai/catalog` → 403 ; `Ai:Token` absent → 403 sur `/api/ai/*`.
- [x] **Étape 2 :** implémenter (comparaison `CryptographicOperations.FixedTimeEquals`) ; tests verts ; commit.

### Tâche 2 : Modification par l'IA et recherche

**Fichiers :** `Api/Services/ItemService.cs`, `LessonService.cs`, `ContentAuthorship.cs`, `Interfaces/IItemService.cs` ; tests dans `ItemServiceTests`, `LessonServiceTests`.

- [x] **Étape 1 :** tests : `UpdateAsync` par l'IA → `PendingReview` ; par le propriétaire → statut inchangé (fait en tâche 1, tests HTTP dans `AiAuthorizationTests`) ; `SearchAsync("Mother")` trouve par anglais normalisé et par français, tous thèmes, 20 au plus, tous statuts.
- [x] **Étape 2 :** implémenter ; tests verts ; commit.

### Tâche 3 : `IAiContentService` (catalogue, contenu de thème, ajout par lot)

**Fichiers :**
- Créer : `Models/Ai/AiModels.cs` (`AiCatalogDomainDto`, `AiCatalogThemeDto`, `StatusCountDto`, `AiThemeContentDto`, `AddItemsRequest`, `AddItemsReport`, `AddItemResult`), `Api/Services/AiContentService.cs`, `Interfaces/IAiContentService.cs`
- Tests : `Services/AiContentServiceTests.cs`

- [x] **Étape 1 :** tests : catalogue avec thèmes inactifs et compteurs par niveau et statut ; contenu d'un thème tous statuts sauf supprimés ; lot créé + doublon (existant + statut) + invalide ; doublon interne au lot ; lot > 50 refusé ; thème inexistant → `content.not_found`.
- [x] **Étape 2 :** implémenter ; tests verts ; commit.

### Tâche 4 : `AiController`

**Fichiers :** `Api/Controllers/AiController.cs` ; tests `Controllers/AiControllerTests.cs`.

- [x] **Étape 1 :** routes de la spec (§ C), toutes en `[AiOnly]`, déléguant aux services ; tests HTTP : ajout par lot, modification qui repasse « à vérifier », suppression, import à blanc ; contenu IA invisible côté apprenant.
- [x] **Étape 2 :** tests verts ; commit.

### Tâche 5 : `IReviewService` et `AdminReviewController`

**Fichiers :**
- Créer : `Models/Content/ReviewModels.cs` (`ReviewQuery`, `ReviewEntryDto`, `ReviewSelection`, `ReviewReport`), `Api/Services/ReviewService.cs`, `Interfaces/IReviewService.cs`, `Api/Controllers/AdminReviewController.cs` ; code `content.invalid_status`
- Tests : `Services/ReviewServiceTests.cs`, cas HTTP dans `AiAuthorizationTests`

- [x] **Étape 1 :** tests : liste paginée éléments + mini-cours filtrée ; compteur ; validation par lot avec une ligne en conflit de version et une déjà validée ; rejet ; journal `Update` avec statut avant / après ; contenu validé visible côté apprenant.
- [x] **Étape 2 :** implémenter ; tests verts ; commit ; **push (fin du bloc 1)**.

## Bloc 2 — Serveur MCP

### Tâche 6 : Client de l'API

**Fichiers :**
- Modifier : `Mcp/EnglishBridge.Mcp.csproj` (SDK Web, paquets `ModelContextProtocol.AspNetCore`, `Microsoft.Extensions.Http`), `Directory.Packages.props`
- Créer : `Mcp/Services/Interfaces/IEnglishBridgeApiClient.cs`, `Mcp/Services/EnglishBridgeApiClient.cs`, `Mcp/Services/ApiClientOptions.cs`
- Tests : `EnglishBridge.Tests/Mcp/EnglishBridgeApiClientTests.cs` (le projet de tests référence `Mcp`)

- [x] **Étape 1 :** tests contre un `HttpMessageHandler` simulé : en-tête `Authorization: Bearer`, URL et corps snake_case, enveloppe d'erreur conservée (code, message, détails), API injoignable → erreur « API indisponible ».
- [x] **Étape 2 :** implémenter ; tests verts ; commit.

### Tâche 7 : Outils MCP

**Fichiers :** `Mcp/Tools/CatalogTools.cs`, `OrganisationTools.cs`, `ItemTools.cs`, `LessonTools.cs`, `ImportTools.cs` ; tests `Mcp/ContentToolsTests.cs`.

- [x] **Étape 1 :** outils de la spec (§ D) avec descriptions en anglais, paramètres décrits, suppressions annotées `Destructive = true` ; une erreur d'API devient un résultat d'outil en erreur (code + message + champs).
- [x] **Étape 2 :** tests : liste des outils exposés ; appel d'outil avec client simulé (succès, doublon, erreur) ; commit.

### Tâche 8 : Hôte HTTP + stdio, jeton d'accès

**Fichiers :** `Mcp/Program.cs`, `Mcp/Extensions/McpServerExtensions.cs`, `Mcp/Extensions/AccessTokenMiddleware.cs`, `Mcp/appsettings.json`, `Mcp/Properties/launchSettings.json` ; tests `Mcp/McpHostTests.cs`.

- [x] **Étape 1 :** tests (`WebApplicationFactory<Program>` du MCP) : `/mcp` sans jeton → 401 + `WWW-Authenticate: Bearer` ; jeton faux → 401 ; jeton correct → `initialize` puis `tools/list` répondent ; démarrage HTTP sans `Mcp:AccessToken` → erreur explicite.
- [x] **Étape 2 :** implémenter ; option `--stdio` (journaux sur stderr) ; test manuel avec MCP Inspector ou un client HTTP sur l'API locale ; commit ; **push (fin du bloc 2)**.

## Bloc 3 — File de validation et finalisation

### Tâche 9 : Écran « À valider »

**Fichiers :**
- Modifier : `admin-routing-module.ts`, `admin-module.ts`, `layout/admin-layout.html` (entrée + compteur), `services/admin-content-service.ts`, `core/api/content-models.ts`
- Créer : `admin/review/review-page.ts|html|scss|spec.ts`

- [ ] **Étape 1 :** service HTTP (liste, compteur, valider, rejeter) avec tests.
- [ ] **Étape 2 :** écran : filtres, tableau avec sélection, actions par ligne et par lot, aperçu de mini-cours, rapport ; tests (sélection, lot, ligne refusée) ; captures 360 / 1280 px ; commit.

### Tâche 10 : Vérification finale et documentation

- [ ] Suite backend complète : 0 échec ; `ng build` et tests frontend verts.
- [ ] Parcours manuel : serveur MCP en HTTP avec jeton, `tools/list`, `add_items` sur l'API locale, élément visible dans la file, validé, visible côté apprenant.
- [ ] Docs : `README.md` (lancer le serveur MCP, configurer les jetons, brancher un client), `ARCHITECTURE.md` (projet `Mcp`, authentification), `BACKEND.md` (serveur MCP), `GLOSSARY.md` (file de validation), feuille de route ; spec `Implémentée` ; PR vers `develop`, fusion.

## Écarts par rapport à la spec

1. **`AiController` créé dès la tâche 1**, avec les routes qui ne demandent aucun nouveau service (modifier et supprimer un élément, mini-cours) : il fallait une route `/api/ai/*` pour tester les filtres d'acteur. La règle « modifié par l'IA → à vérifier » (`ContentAuthorship.AfterUpdate`) est faite dans la même tâche.
2. **Jeton présent mais faux → 401 sur toutes les routes**, y compris quand `Ai:Token` n'est pas configuré : sans en-tête, l'appel reste celui du propriétaire (403 sur `/api/ai/*`). Le refus se fait dans `Extensions/AiTokenMiddleware.cs`, avant les contrôleurs, avec `WWW-Authenticate: Bearer`.
3. **Pas de `IItemService.SearchAsync`** : `ListAsync` cherche déjà le texte (anglais ou français, sans casse) dans tous les thèmes et tous les statuts ; la route `/api/ai/items/search` l'appelle avec une limite de 20.
4. **File de validation : union par projection anonyme** (`ReviewService.ListAsync`) : EF Core ne traduit pas `Concat` après une projection vers un record ; les lignes sont converties en `ReviewEntryDto` après la pagination. Un filtre de type d'élément exclut les mini-cours.
5. **`JsonDefaults` déplacé de `Api/Extensions` vers `Models`** : le serveur MCP doit écrire et lire exactement le même JSON que l'API (snake_case, énumérations en texte) ; c'est une partie du contrat partagé.
6. **Client générique** : `IEnglishBridgeApiClient` expose `Get/Post/Put/DeleteAsync(chemin)` et renvoie `data` ; ce sont les outils qui connaissent les routes. `ApiCallException` dérive de `McpException`, pour que le SDK renvoie son message (enveloppe complète de l'API) à l'IA.
7. **`Program` du serveur MCP en classe nommée** (`EnglishBridge.Mcp.Program`) : le projet de tests référence l'API et le serveur MCP, dont les `Program` de premier niveau entreraient en conflit.
8. **Paramètres des outils en snake_case dans le code C#** (`theme_id`, `is_active`…) : le SDK expose le nom C# du paramètre tel quel, sans option de renommage, et tout le reste du contrat est en snake_case. CA1707 est désactivée pour le seul dossier `Mcp/Tools/` (`.editorconfig` avec la raison). Les paramètres facultatifs en fin de liste ont une valeur par défaut, sinon le SDK les exige.
9. **Tests du serveur MCP de bout en bout** (`Mcp/McpFactory.cs`) : un vrai client MCP (SDK) → le serveur MCP en mémoire → l'API de test (`ApiFactory`) → la base temporaire. `WebApplicationFactory<CatalogTools>` : `Program` du serveur MCP est statique et ne peut pas servir d'argument générique. Le mode stdio est vérifié à la main (initialize, `get_catalog` sur l'API locale).
