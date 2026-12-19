# Conventions backend (C# / ASP.NET Core)

## Langue

- Code, noms techniques, commentaires : **anglais**.
- Messages destinés à l'utilisateur : **français**, mais le serveur renvoie de préférence un **code d'erreur stable** et des `details` structurés ; l'interface compose le texte affiché.
- Documentation (`docs/`) : français.

## Style C#

- `net10.0`, `Nullable` et `ImplicitUsings` activés, avertissements traités comme erreurs dans `Directory.Build.props`.
- Espaces de noms déclarés au niveau du fichier (`namespace EnglishBridge.Api.Services;`) ; l'espace de noms suit le dossier.
- Un type public par fichier, nom du fichier = nom du type.
- Méthodes asynchrones suffixées `Async`, `CancellationToken ct` en dernier paramètre, propagé jusqu'à EF Core.
- `record` pour les DTO et les valeurs immuables ; `class` pour les entités.
- Injection par constructeur principal (`public sealed class ContentService(EnglishBridgeDataContext db, ICurrentUserService currentUser, TimeProvider clock) : IContentService`).
- Classes `sealed` par défaut.
- Heure : toujours `DateTimeOffset` en UTC, obtenu via un `TimeProvider` injecté (jamais `DateTime.Now`), pour pouvoir tester FSRS et les sessions à une date donnée.
- Commentaires : ils expliquent une contrainte ou un « pourquoi », jamais ce que le code dit déjà.

## API REST

- Préfixe `/api`. Routes en kebab-case, ressources au pluriel : `/api/themes/{id}/items`, `/api/review/due-cards`.
- Administration sous `/api/admin/...`, protégée par le rôle `Admin`.
- JSON en **snake_case** (politique globale `JsonNamingPolicy.SnakeCaseLower`) ; énumérations sérialisées en **chaînes** (`JsonStringEnumConverter`). Pas de `[JsonPropertyName]` sauf exception justifiée.
- Paramètres de requête en snake_case : `[FromQuery(Name = "theme_id")]`.
- Toutes les réponses utilisent l'enveloppe `ApiResponse` / `ApiResponse<T>` du projet `Models`.
- Listes paginées par `limit` / `offset`, réponse `PaginatedResponse<T>` avec `meta { offset, limit, total }`. `limit` plafonné côté serveur.
- Documentation OpenAPI générée et servie en développement.

### Codes HTTP

| Code | Usage |
| --- | --- |
| 200 / 201 | Succès (201 avec la ressource créée) |
| 400 | Requête mal formée (validation de forme) |
| 401 / 403 | Jeton invalide (`auth.invalid_token`) / appelant non autorisé sur cette route (`auth.forbidden`) |
| 404 | Ressource introuvable ou hors du périmètre de l'appelant |
| 409 | Conflit : **doublon** (l'élément existant est renvoyé dans `data`), modification concurrente |
| 422 | Règle métier refusée (ex. supprimer un contenu validé depuis le MCP) |

### Erreurs

- Un middleware global transforme toute exception non gérée en `ApiResponse` 500, sans fuite de détail technique hors développement.
- Les refus métier ne passent pas par des exceptions : le service renvoie un résultat d'échec avec un `error_code` constant (ex. `content.duplicate`, `content.validated_not_deletable`).

## Services

Les règles complètes sont dans [ARCHITECTURE.md](ARCHITECTURE.md#règles-des-services). En résumé :

- Contrôleurs dans `Controllers/`, services dans `Services/`, interfaces dans `Services/Interfaces/`. Aucun autre dossier de code métier.
- Chaque service a son interface ; contrôleurs et services ne dépendent que des interfaces.
- Un contrôleur ne contient aucune règle et n'accède jamais au `DbContext`.
- Calculs purs (FSRS, notation, états) dans des services sans accès à la base, testés unitairement.
- Pas de repository : les services utilisent `EnglishBridgeDataContext` ; les requêtes partagées sont des extensions dans `Entities/Extensions/`.
- Toute écriture passe par `SaveChangesAsync` du `DbContext`, où l'intercepteur d'audit enregistre l'acteur (`User` ou `Ai`), l'entité, l'avant et l'après.
- Une opération qui écrit plusieurs agrégats se fait dans une transaction explicite.

## Configuration et secrets

- Options typées (`IOptions<T>`) liées à une section de `appsettings.json`, validées au démarrage (`ValidateOnStart`).
- **Aucun secret dans le dépôt**, même en commentaire : chaînes de connexion, clés JWT, clés d'API d'images passent par `dotnet user-secrets` en local et des variables d'environnement en production.
- `appsettings.Development.json` ne contient que des valeurs sans risque (ports locaux, niveaux de log).
- Secrets de l'API : `ConnectionStrings:Default`, `Jwt:SigningKey` (32 octets au moins, sinon l'API ne démarre pas), `Accounts:AdminEmails`, `Ai:Token`.

## Révision espacée (FSRS)

- `FsrsScheduler` est un portage du planificateur officiel **py-fsrs 6.3.4** (réglages par défaut, sans aléa d'espacement). Il est pur : il reçoit l'état d'une carte et l'heure, et renvoie le nouvel état.
- Sa fidélité est vérifiée par `FsrsSchedulerTests` contre `tests/EnglishBridge.Tests/Fsrs/fsrs-reference.json`, produit par py-fsrs lui-même. Pour changer de version de FSRS : modifier `requirements.txt`, régénérer les valeurs (commande en tête de `generate_reference.py`), puis adapter le portage jusqu'à ce que les tests repassent.
- Réglages (section `Learning`, valeurs par défaut) : `NewItemsPerDay` 10, `MaxReviewsPerDay` 100, `AcquiredDays` 7, `MasteredDays` 30. « Aujourd'hui » se compte dans le fuseau IANA envoyé par le navigateur (`?tz=`), UTC sinon.
- Toute requête de progression filtre par l'apprenant connecté ; la carte d'un autre répond 404.

## Tableau de bord

- `DashboardService` lit l'historique de l'apprenant (réponses jointes à ses cartes, passages terminés) et le catalogue validé, puis calcule en mémoire : les jours se comptent dans le fuseau `?tz=`. Les calculs eux-mêmes (série, record, temps plafonné, élément devenu acquis, niveau actuel) sont dans la classe pure `DashboardCalculator`, testée seule.
- Temps d'étude : réponses plafonnées à 60 s, passages à 30 min. Les « cartes révisées » et le taux de réussite ne comptent que les réponses de session ; la série compte aussi les tests et mini-quiz terminés.
- Aucune table de résumé : si la page devient lente, une table de cumuls par jour pourra être ajoutée sans changer l'API.

## Exercices, questions et tests

- Une question est composée par `QuestionBuilder` (pur, sans base) et corrigée par `QuestionGrader` ; `TestService` les orchestre (test de fin de thème, mini-quiz, exercices des mini-cours). La réponse attendue n'est jamais envoyée au navigateur avant la correction.
- Un passage (`TestResult`) garde l'instantané de ses questions et réponses en jsonb : modifier un exercice ne change pas un test déjà passé.
- Un élément raté dans un test de fin de thème est noté « À revoir » sur sa carte (`CardReviews.Apply`, origine `ReviewOrigin.Test`) ; ces réponses ne comptent pas dans les quotas et les compteurs du jour.
- Réglages (section `Tests`) : `PassScore` 80, `AcquiredShare` 80, `MaxQuestions` 20, `MaxFreeExercises` 5, `QuizMinItems` 3, `QuizMinQuestions` 5, `QuizMaxQuestions` 8.

## Authentification et autorisation

- Un contrôleur déclare son accès par politique : `[Authorize(Policy = AuthPolicies.Learner)]`, `AuthPolicies.Admin` ou `AuthPolicies.Ai` (classe `AuthPolicies` dans `Extensions/`). Une route sans attribut est publique (santé, connexion, inscription).
- L'utilisateur courant se lit avec `ICurrentUserService` (`ActorType`, `ActorId`, `IsAdmin`), jamais dans les revendications brutes ; il alimente aussi le journal des actions.
- Tout changement du tampon de sécurité d'un compte (mot de passe, rôle, désactivation, suppression) appelle `ISessionValidationService.Forget` pour que ses jetons d'accès soient refusés tout de suite.
- Les règles de comptes (dernier admin, soi-même, verrouillage) sont dans `AccountService` et `UserAdminService` ; un contrôleur ne fait que traduire le résultat.
- Tests d'API : `ApiFactory.CreateLearnerClientAsync()`, `CreateAdminClientAsync()`, `CreateAiClient()` ; tests de services de comptes : `AccountHost`.

## Journalisation

- `ILogger<T>` avec messages structurés (`logger.LogInformation("Item {ItemId} added to {ThemeId}", ...)`), jamais d'interpolation de chaîne.
- Ne jamais journaliser un jeton, un mot de passe ou le contenu d'un en-tête d'authentification.

## Serveur MCP

- Chaque outil MCP correspond à un ou plusieurs appels de l'API ; aucune règle métier dans le serveur MCP.
- Les descriptions d'outils sont écrites pour l'IA : ce que fait l'outil, ses limites, le format attendu, en anglais.
- Les erreurs de l'API (doublon, refus) sont renvoyées à l'IA telles quelles, avec le code d'erreur, pour qu'elle puisse s'adapter : `ApiCallException` (dérivée de `McpException`) devient une erreur d'outil. Une API injoignable donne `api.unavailable`, sans détail technique.
- Outils déclarés avec `[McpServerToolType]` / `[McpServerTool]`, un fichier par domaine dans `Tools/`. Paramètres en snake_case (comme le JSON de l'API) ; un paramètre facultatif a une valeur par défaut. Annotations : `ReadOnly` pour les lectures, `Destructive` pour les suppressions.
- Les outils appellent uniquement `/api/ai/*`. Un outil par opération lisible par l'IA ; les traitements par lot (ajout d'éléments) renvoient un rapport ligne par ligne (`created`, `duplicate`, `invalid`).
- La **charte éditoriale** (`Guides/charte-editoriale.md`) est la seule source des consignes de qualité du contenu : elle est servie par l'outil `get_editorial_guide`, la ressource `englishbridge://guides/charte-editoriale` et rappelée par les consignes du serveur. Une règle de qualité nouvelle va dans la charte ; elle devient une règle de l'API seulement si elle doit être imposée. Les scénarios prêts à l'emploi sont des prompts MCP (`[McpServerPromptType]`, `WorkPrompts`).
- Tests : client de l'API testé avec un faux `HttpMessageHandler` ; bout en bout avec `McpFactory`, qui branche le serveur MCP sur une API de test en mémoire.
