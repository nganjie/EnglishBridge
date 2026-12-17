# Stratégie de tests

## Ce qu'on teste, et où

Un seul projet de tests, `EnglishBridgeBackend/tests/EnglishBridge.Tests`, dont les dossiers reprennent ceux de l'API : `Services/`, `Controllers/`, et `Fixtures/` pour la fabrique d'application et la base de test partagées.

| Niveau | Dossier | Outils | Ce qui y va |
| --- | --- | --- | --- |
| Unitaire | `EnglishBridge.Tests/Services/` | xUnit, Shouldly | Services de calcul pur : FSRS, notation des exercices, états d'acquisition, ordre du parcours ; extensions pures (normalisation anti-doublon). Rapides, sans base ni horloge réelle. |
| Service + base | `EnglishBridge.Tests/Services/` | xUnit, Shouldly, PostgreSQL réel | Services qui écrivent : doublon refusé, contenu IA en « à vérifier », journal des actions. Le service est appelé directement, sur une vraie base. |
| Intégration HTTP | `EnglishBridge.Tests/Controllers/` | xUnit, Shouldly, `WebApplicationFactory`, PostgreSQL réel | Endpoints de bout en bout : codes HTTP, format JSON, rôles. |
| Frontend | `EnglishBridge.Web` | Vitest (déjà configuré par Angular) | Services `data-access`, logique des composants non triviale (correction d'une réponse, enchaînement de la session). |

**Pas d'EF InMemory** : il ignore les contraintes d'unicité, les transactions et les types PostgreSQL, alors que plusieurs règles métier en dépendent. 

### Base de test

- Les tests utilisent **l'instance PostgreSQL déjà disponible** : celle installée sur le poste en local, un service PostgreSQL du runner en CI. Aucun conteneur n'est lancé par les tests.
- La chaîne de connexion vient de la variable `ConnectionStrings__Tests` (ou `dotnet user-secrets` du projet de tests). Elle désigne un compte autorisé à créer des bases (`CREATEDB`), **jamais** la base de développement ni celle de production.
- Au début d'une exécution, `Fixtures/TestDatabaseFixture` crée une base temporaire `englishbridge_test_<identifiant>`, y applique les migrations, puis la supprime à la fin. Les données de développement ne sont jamais touchées.
- Entre deux tests, les tables sont vidées (`TRUNCATE … CASCADE`) pour que chaque test parte d'un état connu.

### Composants Angular

- Un composant déclaré dans un module (`standalone: false`) se teste en **important son module de fonctionnalité** (`imports: [AdminModule]`), jamais en le redéclarant : il dispose ainsi des mêmes dépendances (formulaires, icônes, `SharedModule`) qu'à l'exécution.
- Fournir `provideZonelessChangeDetection()`, `provideRouter([])` si le module a des routes, et `provideHttpClient()` + `provideHttpClientTesting()` ; chaque test se termine par `HttpTestingController.verify()`.
- On teste le comportement visible : ce qui est affiché, la requête envoyée (URL, méthode, corps), le message d'erreur après un refus de l'API.

## Méthode

- **TDD pour les règles du domaine et de l'API** : écrire le test qui échoue, le voir échouer, implémenter, le voir passer. Les plans suivent ce rythme.
- Un bug corrigé arrive avec le test qui l'aurait détecté.
- Les dates sont injectées (`TimeProvider`, `FakeTimeProvider`) : aucun test ne dépend du jour où il tourne.

## Nommage

- Classe : `<Classe testée>Tests` (`FsrsSchedulerTests`).
- Méthode : `Méthode_Situation_RésultatAttendu` en anglais (`Schedule_AfterAgainRating_ShortensInterval`).
- Structure Arrange / Act / Assert, séparée par une ligne vide.

## Commandes

Les tests .NET passent par Microsoft.Testing.Platform (activé dans `global.json` à la racine, requis par xUnit v3 sur le SDK .NET 10) : d'où l'option `--solution`. `ConnectionStrings:Tests` doit être définie (voir le README).

```bash
dotnet test --solution EnglishBridgeBackend/EnglishBridgeBackend.slnx
```

```bash
cd EnglishBridge.Web && npx ng test --watch=false
```

## Règle de fusion

Une PR n'est fusionnée dans `develop` que si la CI est verte : compilation backend et frontend, tous les tests, et aucune migration en attente.
