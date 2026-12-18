# Exercices, mini-quiz et tests de fin de thème — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** l'apprenant vérifie ce qu'il sait : mini-quiz en fin de session, test de fin de thème qui valide le thème, mini-cours présenté à la première rencontre avec ses exercices. Le contenu gagne les exercices, écrits par l'IA ou l'administrateur.

**Architecture :** un nouveau contenu `Exercise` (même cycle que les éléments et mini-cours : statut, journal, file « À valider », import, MCP). Un service pur `QuestionBuilder` compose les questions (générées depuis les éléments, ou tirées des exercices) et `QuestionGrader` les corrige. `TestService` gère les passages (`test_results`, instantané des questions) pour le test de fin de thème et le mini-quiz. `StudySessionService` gagne deux étapes : `lesson` et `quiz`. Côté frontend, les composants de question vivent dans `shared/` (utilisés par la session et par le nouveau `TestsModule`).

**Spec :** `docs/specs/2026-12-18-quiz-tests-design.md`

**Branche :** `feature/quiz-tests` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core + PostgreSQL 16 / Angular 22 (NgModule, signals) / xUnit v3 / Vitest.

## Écarts par rapport à la spec (décidés à la planification)

1. **Mots à remettre dans l'ordre mélangés par le serveur.** Le mélange est fait à la composition et gardé dans l'instantané : une reprise affiche le même ordre, et la réponse attendue n'est jamais envoyée au navigateur.
2. **Passer le mini-quiz.** `POST /api/study/quiz/skip` enregistre un passage `SessionQuiz` terminé, sans question ni note : le mini-quiz n'est plus proposé ce jour-là.
3. **Étape `quiz` en fin de session seulement.** Elle apparaît quand il n'y a plus de carte due ni d'élément nouveau (à la place de « terminé »), pas au milieu.
4. **Compteurs du jour.** Les réponses notées par un test (`origin = Test`) ne comptent ni dans le quota de révisions, ni dans les compteurs de la session (cartes revues, taux de réussite).
5. **Unicité des exercices.** Un exercice est unique par thème, niveau, type et énoncé (comparaison sans casse) : l'import ignore les doublons comme pour les éléments.
6. **Éléments liés en tableau.** `exercises.item_ids` est un tableau `uuid[]` (index GIN) plutôt qu'une table `exercise_items` : les liens figurent ainsi dans l'instantané du journal avec le reste de l'exercice, et un élément n'est jamais supprimé physiquement. Les choix et réponses sont aussi des tableaux `text[]`.
7. **QCM sans assez de mauvaises réponses.** Il devient une question « comment dit-on… ? » (anglais à taper) plutôt qu'un « que veut dire… ? » à taper : la traduction française d'un élément est trop variable pour une réponse tapée.
8. **Routes du mini-quiz et des mini-cours.** Le mini-quiz démarre par `POST /api/study/quiz` (il crée un passage, ce n'est pas une lecture) ; les exercices d'un mini-cours se lisent par `GET /api/lessons/{id}/exercises` pour la page d'un thème. Un mini-quiz commencé puis passé est clos sans note.
9. **Réponse tapée en français** (traduction anglais → français) : vérifiée par le même `AnswerChecker` (casse, accents et ponctuation ignorés) ; les contractions anglaises n'y jouent pas.
10. **Un seul composant de question** (décidé à l'implémentation). `shared/ui/question/` (`app-question`) gère les trois formats et la correction, au lieu de cinq composants dans `shared/questions/` : les formats partagent la consigne, l'énoncé, le bouton et le retour, et `shared/ui/` est le dossier des briques partagées. Les exercices de vérification d'un mini-cours sont un composant partagé (`app-lesson-check`), affiché sur la page d'un thème et dans l'étape « mini-cours » de la session ; le bloc « test » de la page d'un thème est un composant à part (`app-theme-test`), pour rester dans le budget de styles.

## Contraintes globales

- `docs/BACKEND.md` : uniquement `Controllers/`, `Services/` (+ `Interfaces/`), `Extensions/` dans l'API ; chaque service a son interface.
- Noms de `docs/GLOSSARY.md` : `Exercise`, `TestResult`, `ThemeValidation`. Pas de table `tests` en V1 : le type de test est une colonne de `test_results` (le glossaire est corrigé).
- Toute lecture d'un passage filtre par l'apprenant connecté ; le passage d'un autre renvoie 404.
- La réponse attendue n'est jamais envoyée avant la correction.
- TDD pour la composition, la correction, les tests et la session ; tests d'intégration sur PostgreSQL réel.
- Frontend : une classe par élément, styles par les mixins `ds`, aucune couleur en dur ; captures 360 et 1280 px, clair et sombre.
- Les tests existants restent verts à chaque tâche.

---

### Tâche 1 : données

**Fichiers :** `Models/Content/ExerciseType.cs`, `TranslationDirection.cs` ; `Models/Tests/TestKind.cs`, `QuestionFormat.cs` ; `Models/Study/ReviewOrigin.cs` ; `Entities/Data/Exercise.cs`, `TestResult.cs`, `LessonView.cs` ; `Entities/Configurations/ExerciseConfiguration.cs`, `TestConfiguration.cs` ; `ReviewLog.Origin` ; migration `AddQuizTests` ; `Api/Extensions/TestsOptions.cs`.

- [x] **Étape 1 :** entités et configuration EF.
  - `exercises` (contenu) : `theme_id`, `level`, `type`, `direction`, `prompt`, `prompt_translation`, `choices` et `answers` en jsonb, `explanation`, `lesson_id` ; index unique (`theme_id`, `level`, `type`, `prompt`) hors supprimés.
  - `test_results` : `user_id` (cascade), `kind`, `theme_id`, `level`, `questions` et `answers` en jsonb, `score` (nullable), `passed`, `started_at`, `completed_at` ; index (`user_id`, `kind`, `theme_id`, `level`).
  - `lesson_views` : clé (`user_id`, `lesson_id`), `seen_at`.
  - `review_logs.origin` (`Session` par défaut).
- [x] **Étape 2 :** migration ; test de schéma (tables, index, valeur par défaut de `origin`).
- [x] **Étape 3 :** `TestsOptions` (section `Tests`) : `PassScore` = 80, `AcquiredShare` = 80, `MaxQuestions` = 20, `MaxFreeExercises` = 5, `QuizMinItems` = 3, `QuizMinQuestions` = 5, `QuizMaxQuestions` = 8 ; validées au démarrage.
- [x] **Étape 4 :** commit `feat(tests): exercices, passages et mini-cours vus en base`.

### Tâche 2 : exercices (service, administration, IA)

**Fichiers :** `Models/Content/ExerciseModels.cs` ; `Api/Services/Interfaces/IExerciseService.cs`, `Api/Services/ExerciseService.cs` ; `Api/Controllers/AdminExercisesController.cs` ; `AiController` (routes `ai/exercises`).

- [x] **Étape 1 : tests qui échouent.**
  - Validation par type : QCM (3 à 5 choix distincts, au moins une réponse, toutes parmi les choix), phrase à compléter (`___` exactement une fois), traduction (sens obligatoire), mots à ordonner (au moins deux mots) ; énoncé et réponses obligatoires ; longueurs.
  - Thème existant ; éléments liés du même thème ; mini-cours lié du même thème et niveau.
  - Statut selon l'auteur (IA → « à vérifier ») ; une correction de l'IA repasse « à vérifier » ; version obligatoire en modification ; doublon → `content.name_taken` ; suppression logique et journal.
- [x] **Étape 2 : implémenter** (même forme que `LessonService`), routes `api/admin/exercises` et `api/ai/exercises`.
- [x] **Étape 3 :** commit `feat(tests): gestion des exercices`.

### Tâche 3 : exercices dans la file, l'import, le contenu de l'IA et le MCP

**Fichiers :** `ReviewService`, `ReviewModels` ; `ContentImportService`, `ImportModels` ; `AiContentService` ; `Mcp/Tools/ExerciseTools.cs`.

- [x] **Étape 1 : tests qui échouent** — la file liste, compte, valide et rejette les exercices ; l'import crée les exercices d'un thème (éléments liés retrouvés par leur texte anglais dans le thème, mini-cours par son titre), ignore les doublons, rapporte les erreurs par chemin ; `get_theme_content` et le catalogue de l'IA comptent les exercices.
- [x] **Étape 2 : implémenter**, puis les outils MCP `add_exercises`, `update_exercise`, `delete_exercise`, `list_exercises` (description qui fixe la forme attendue de chaque type).
- [x] **Étape 3 :** commit `feat(tests): exercices dans la file, l'import et le MCP`.

### Tâche 4 : composition et correction des questions

**Fichiers :** `Models/Tests/TestModels.cs` ; `Api/Services/Interfaces/IQuestionBuilder.cs`, `QuestionBuilder.cs`, `IQuestionGrader.cs`, `QuestionGrader.cs`.

- [x] **Étape 1 : tests qui échouent** (aléa à graine fixe).
  - Question de sens (QCM) : 3 distracteurs du même thème et niveau, complétés par le même niveau ailleurs ; traduction identique à la bonne écartée ; pas assez de distracteurs → question à taper.
  - Question « comment dit-on » : réponse attendue = anglais de l'élément.
  - Exercice : format déduit du type ; mots mélangés différents de l'ordre attendu (sauf phrase de deux mots identiques).
  - Test : une question par élément, plafond de 20, environ moitié QCM, exercices liés préférés à la question générée, jusqu'à 5 exercices libres.
  - Mini-quiz : 5 à 8 questions sur les éléments du jour.
  - Correction : QCM et mots ordonnés exacts après normalisation ; réponses tapées par `AnswerChecker` contre chaque réponse acceptée ; réponse vide fausse.
- [x] **Étape 2 : implémenter.** Une question porte : format, énoncé, aide en français, choix ou mots, source (élément ou exercice), compétence de la carte visée ; réponses et explication restent dans l'instantané.
- [x] **Étape 3 :** commit `feat(tests): composition et correction des questions`.

### Tâche 5 : test de fin de thème

**Fichiers :** `Api/Services/Interfaces/ITestService.cs`, `TestService.cs` ; `Api/Controllers/TestsController.cs` ; `ThemesController` (route `themes/{id}/test`) ; `StudySessionService` (quota hors tests).

- [x] **Étape 1 : tests qui échouent.**
  - État : indisponible tant qu'un élément validé du niveau n'a pas de carte (nombre restant) ; meilleure note ; réussi ; thème validé (réussi et 80 % des éléments acquis ou maîtrisés) ; historique.
  - Démarrer : crée le passage ou reprend celui en cours ; questions sans réponses.
  - Répondre : enregistre ; index hors limites → 400 ; passage terminé → 409 `test.already_finished` ; passage d'un autre → 404.
  - Terminer : note, réussite, correction ; questions sans réponse fausses ; cartes des éléments ratés notées « À revoir » (journal `origin = Test`), non comptées dans le quota ni les compteurs du jour ; bonne réponse sans effet.
- [x] **Étape 2 : implémenter**, routes du tableau C de la spec.
- [x] **Étape 3 :** commit `feat(tests): test de fin de thème`.

### Tâche 6 : mini-cours et mini-quiz dans la session

**Fichiers :** `StudyModels` (étapes `Lesson`, `Quiz`) ; `StudySessionService` ; `TestService` (quiz) ; `StudyController` ; `ExercisesController` (`exercises/{id}/check`).

- [x] **Étape 1 : tests qui échouent.**
  - Avant le premier élément nouveau d'un thème et niveau, ses mini-cours validés non vus sont présentés, un par un, avec leurs exercices validés ; « vu » ne le présente plus ; un mini-cours non validé n'est jamais présenté.
  - Fin de session : étape `quiz` si au moins 3 éléments vus ou révisés aujourd'hui et aucun quiz ce jour ; sinon « terminé ». Démarrer le quiz, répondre (correction immédiate), terminer ; passer.
  - `exercises/{id}/check` : correction sans rien enregistrer ; exercice non validé → 404.
- [x] **Étape 2 : implémenter.**
- [x] **Étape 3 :** commit `feat(tests): mini-cours et mini-quiz dans la session`.

### Tâche 7 : frontend — modèles et composants de question

**Fichiers :** `core/api/test-models.ts`, `test-api.ts` (+ spec) ; `shared/questions/` (`question-view`, `choice-question`, `typed-question`, `reorder-question`, `question-feedback`).

- [x] **Étape 1 :** modèles et appels (tests du service).
- [x] **Étape 2 :** composants : QCM (touches 1 à 5), réponse tapée (phrase à compléter avec le trou dans l'énoncé), mots à ordonner (clic pour placer ou retirer), retour « juste / faux » avec la bonne réponse et l'explication ; tests.
- [x] **Étape 3 :** commit `feat(tests): composants de question`.

### Tâche 8 : frontend — test de fin de thème

**Fichiers :** `features/tests/` (`tests-module`, `test-page`, `test-result`) ; `app-routing-module.ts` (`tests/:id`) ; `features/theme/` (bouton, pastilles, exercices des mini-cours).

- [x] **Étape 1 :** page du test (progression, une question par écran, retour à la question précédente, terminer avec confirmation s'il reste des questions) ; résultat (note, réussite, erreurs avec la bonne réponse et l'explication, « Repasser le test ») ; tests.
- [x] **Étape 2 :** page d'un thème : « Passer le test » ou grisé avec le nombre restant, pastille « Test réussi (85 %) » ou « Thème validé » ; exercices de vérification dans l'onglet Mini-cours ; tests.
- [x] **Étape 3 :** commit `feat(tests): écrans du test de fin de thème`.

### Tâche 9 : frontend — mini-cours et mini-quiz dans la session

**Fichiers :** `features/study/` (`lesson-step`, `quiz-step`, `study-page`).

- [x] **Étape 1 :** étape mini-cours (contenu bilingue, exercices corrigés tout de suite, « Continuer ») ; étape mini-quiz (« Commencer » ou « Passer », une question à la fois avec correction, bilan) ; tests.
- [x] **Étape 2 :** commit `feat(tests): mini-cours et mini-quiz dans l'écran de session`.

### Tâche 10 : frontend — administration des exercices

**Fichiers :** `admin/exercises/` (`exercises-page`, `exercise-form`) ; `admin-routing-module.ts`, menu ; `admin/review/` (exercices dans la file) ; `admin-content-service.ts`.

- [x] **Étape 1 :** page « Exercices » (filtres thème, niveau, type, statut ; formulaire adapté au type, éléments liés, mini-cours lié ; aperçu) ; file « À valider » avec les exercices ; tests.
- [x] **Étape 2 :** commit `feat(tests): administration des exercices`.

### Tâche 11 : vérification et livraison

- [ ] **Étape 1 :** `dotnet build`, `dotnet test`, `npx ng build`, `npx ng test --watch=false`, `npm run lint:styles`, `lint:templates`, `test:styles`.
- [ ] **Étape 2 :** parcours réel dans un navigateur (exercice créé par l'admin, session avec mini-cours et mini-quiz, test réussi puis raté, thème validé) à 360 et 1280 px, clair et sombre.
- [ ] **Étape 3 :** documentation : `GLOSSARY.md` (exercice, résultat de test, origine d'une réponse, mini-cours vu ; table `tests` retirée), `BACKEND.md` (tests et questions), `docs/README.md` ; spec marquée implémentée.
- [ ] **Étape 4 :** PR vers `develop`, fusion.
