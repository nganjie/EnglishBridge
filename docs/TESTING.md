# Stratégie de tests

## Ce qu'on teste, et où

| Niveau | Projet | Outils | Ce qui y va |
| --- | --- | --- | --- |
| Domaine | `backend/tests/EnglishBridge.Domain.Tests` | xUnit, Shouldly | Règles pures : FSRS, normalisation anti-doublon, états d'acquisition, ordre du parcours, notation des exercices. Rapides, sans base ni horloge réelle. |
| Intégration API | `backend/tests/EnglishBridge.Api.Tests` | xUnit, Shouldly, `WebApplicationFactory`, Testcontainers (PostgreSQL) | Endpoints de bout en bout sur une vraie base : doublon refusé en 409, contenu IA en « à vérifier », rôles, journal des actions, migrations appliquées. |
| Frontend | `frontend` | Vitest (déjà configuré par Angular) | Services `data-access`, logique des composants non triviale (correction d'une réponse, enchaînement de la session). |

**Pas d'EF InMemory** : il ignore les contraintes d'unicité, les transactions et les types PostgreSQL, alors que plusieurs règles métier en dépendent. Les tests d'intégration démarrent un conteneur PostgreSQL (Docker requis en local et en CI).

## Méthode

- **TDD pour les règles du domaine et de l'API** : écrire le test qui échoue, le voir échouer, implémenter, le voir passer. Les plans suivent ce rythme.
- Un bug corrigé arrive avec le test qui l'aurait détecté.
- Les dates sont injectées (`TimeProvider`, `FakeTimeProvider`) : aucun test ne dépend du jour où il tourne.

## Nommage

- Classe : `<Classe testée>Tests` (`FsrsSchedulerTests`).
- Méthode : `Méthode_Situation_RésultatAttendu` en anglais (`Schedule_AfterAgainRating_ShortensInterval`).
- Structure Arrange / Act / Assert, séparée par une ligne vide.

## Commandes

```bash
dotnet test backend/EnglishBridge.slnx
```

```bash
cd frontend && npx ng test --watch=false
```

## Règle de fusion

Une PR n'est fusionnée dans `develop` que si la CI est verte : compilation backend et frontend, tous les tests, et aucune migration en attente.
