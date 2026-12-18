# Plan — Tests de positionnement et de niveau

Spec : [`2026-12-18-tests-positionnement-niveau-design.md`](../specs/2026-12-18-tests-positionnement-niveau-design.md)
Branche : `feature/tests-positionnement-niveau`

## Choix d'implémentation

- **Un palier = un passage** `test_results` de type `Placement` (son `level` = le palier). Une série de positionnement commence toujours par un palier A1 (le plus bas qui a du contenu) : la série en cours se déduit des passages depuis le dernier palier de départ. Pas de nouvelle colonne.
- **Test de niveau** : passage de type `Level` (son `level`, sans thème). Les routes existantes `/api/tests/{id}/…` servent pour répondre et terminer.
- `ILevelService` : état de chaque niveau (thèmes à valider, test, validé) et **porte de la session** (niveau de départ, premier niveau non validé).
- `IPlacementService` : série de positionnement ; appelé par `TestService.FinishAsync` à la fin d'un palier pour fixer le niveau de départ.

## Écarts constatés

- **Test de niveau commencé, toujours ouvert** : un test raté renvoie ses erreurs en révision, ce qui fait retomber la part d'éléments acquis et refermerait le test. Une fois un passage commencé, le test reste donc ouvert pour être repassé.
- **Ordre des cartes en avance** (session du jour) : à égalité, la carte la plus tôt due passe d'abord (sinon l'ordre dépendait de l'identifiant et « écouter » pouvait passer avant « produire »).

- **Entrée « Tests »** dans le menu latéral seulement : la barre d'onglets du mobile est déjà pleine ; sur mobile, la page s'ouvre depuis le profil et le bilan de session.

## Tâches

### Tâche 1 : composition et test de niveau (backend)

- [x] `QuestionBuilder.BuildLevelTest` : au moins une question par thème, puis tirage, plafond configurable.
- [x] `TestsOptions` : `LevelTestQuestions = 30`, `PlacementQuestions = 10`, `PlacementMinQuestions = 4`.
- [x] `ILevelService` / `LevelService` : état des niveaux (P6), démarrage ou reprise du test de niveau (P7), porte de la session (P5, P9).
- [x] `TestService.FinishAsync` : un test de niveau renvoie ses erreurs en révision (P8).
- [x] `DashboardCalculator.Standing` : un niveau validé par son test compte comme acquis.
- [x] Tests unitaires et d'intégration.

### Tâche 2 : positionnement (backend)

- [x] `IPlacementService` / `PlacementService` : état, démarrer, reprendre, recommencer, palier suivant, résultat (P2 à P4) ; niveau de départ mis à jour, aucune carte créée.
- [x] Contrôleurs : `GET /api/tests/overview`, `GET|POST /api/placement`, `POST /api/levels/{level}/test`.
- [x] Tests.

### Tâche 3 : session du jour (backend)

- [x] `NextNewItemAsync` et le compte des nouveaux éléments suivent la porte (P5, P9) ; le focus passe outre.
- [x] `StudySessionDto.LockedLevel` : niveau dont le test débloque la suite.
- [x] Tests (y compris les tests existants qui mélangent les niveaux).

### Tâche 4 : frontend

- [x] API (`TestApi` : aperçu, positionnement, test de niveau).
- [x] Page « Tests » (`/tests`) et entrée de menu ; passage du positionnement (enchaînement des paliers, résultat).
- [x] Écran proposé après l'inscription (P1) ; lien « Refaire le test de positionnement » au profil.
- [x] Test de niveau sur l'écran existant (« Repasser le test »).
- [x] Session : message « Passe le test A2 pour continuer ».
- [x] Tests, captures 360 et 1280 px.

### Tâche 5 : vérification, documentation, PR

- [x] Suites complètes.
- [x] `GLOSSARY.md`, `FRONTEND.md` ; spec « Implémentée ».
- [x] PR vers `develop`.
