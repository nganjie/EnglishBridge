# Révision espacée (FSRS) — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** chaque jour, l'apprenant connecté ouvre sa session : révisions dues, puis une dizaine d'éléments nouveaux, chacun révisé en « reconnaître » et « produire » ; FSRS calcule la prochaine échéance de chaque carte.

**Architecture :** trois tables propres à l'apprenant (`review_cards`, `review_logs`, `learning_focus`). Deux services purs, sans base : `FsrsScheduler` (portage de py-fsrs 6.3.4) et `AnswerChecker`. `StudySessionService` calcule la file du jour à chaque appel (aucune table de session) et enregistre les réponses ; `ProgressService` déduit l'état des éléments d'un thème. Côté frontend, un module `StudyModule` (`/session`) affiche une étape à la fois ; l'accueil et la page d'un thème montrent la session et les états.

**Spec :** `docs/specs/2026-12-17-revision-fsrs-design.md`

**Branche :** `feature/revision-fsrs` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core + PostgreSQL 16 / Angular 22 (NgModule, signals) / xUnit v3 / Vitest ; Python 3 et `fsrs==6.3.4` uniquement pour produire les valeurs de référence.

## Écarts par rapport à la spec (décidés à la planification)

1. **Vérification de « produire » en deux temps.** La route `/answer` du tableau C ne reçoit que la note. La réponse tapée est d'abord envoyée à `POST /api/study/cards/{id}/check` (`answer` → `correct`, `expected`), qui n'enregistre rien ; l'apprenant choisit ensuite sa note (Bien par défaut si c'est juste, À revoir si c'est faux, Difficile avec « J'avais bon »), envoyée à `/answer`. Raison : la note dépend de la correction, que l'écran doit afficher avant.
2. **Carte « produire » plus loin dans la session (R9).** À sa création, la carte « produire » d'un nouvel élément reçoit une échéance à **maintenant + 5 minutes** (la carte « reconnaître » est due tout de suite). Elle passe ainsi après d'autres étapes, sans file mémorisée.
3. **Cartes en apprentissage en fin de session (R9).** Quand plus rien n'est dû ni nouveau, une carte en apprentissage ou en réapprentissage dont l'échéance tombe dans les **20 minutes** est posée en avance, plutôt que de faire attendre l'apprenant ; FSRS la note à l'heure réelle. Au-delà de 20 minutes, la session est terminée et la carte reviendra plus tard.
4. **Comptage des quotas (R5).** « Nouveaux du jour » = éléments dont les cartes ont été créées depuis minuit (fuseau de l'apprenant). « Révisions du jour » = réponses du jour sur des cartes en état `Review` avant la note. Les cartes en apprentissage ou en réapprentissage ne sont pas plafonnées.
5. **Pas de table `sessions`.** `GLOSSARY.md` prévoyait une table pour la session quotidienne ; elle n'est pas nécessaire, la file est recalculée à chaque appel. Le glossaire est corrigé.
6. **Protection contre le double envoi.** La note s'accompagne du nombre de réponses déjà données à la carte (`reps`, lu dans l'étape affichée) ; s'il a changé, ou si deux réponses arrivent en même temps (jeton de concurrence sur `reps`), la réponse est refusée en 409 `study.card_not_due`. Sans cela, une carte en apprentissage, de nouveau due dans la minute, aurait accepté un double clic.
7. **Ordre en fin de session.** Parmi les cartes en apprentissage posées en avance, la moins récemment vue passe d'abord, pour ne pas reposer aussitôt la carte qu'on vient de rater.
8. **Nom de l'état d'un élément.** `GLOSSARY.md` le nommait déjà `MasteryState` : c'est ce nom qui est utilisé dans le code.

## Contraintes globales

- `docs/BACKEND.md` : uniquement `Controllers/`, `Services/` (+ `Interfaces/`), `Extensions/` dans l'API ; chaque service a son interface ; versions NuGet dans `Directory.Packages.props`.
- Noms de `docs/GLOSSARY.md` : `ReviewCard`, `ReviewLog`, `Skill`, `ReviewRating`, `StudySession…`. `ReviewService` désigne déjà la file de validation du contenu : ne pas le réutiliser.
- Toute requête filtre par l'apprenant connecté (`ICurrentUserService.ActorId`) ; la carte d'un autre renvoie 404.
- TDD pour FSRS, la vérification des réponses et la file de session ; tests d'intégration sur PostgreSQL réel.
- Frontend : une classe par élément, styles par les mixins `ds`, aucune couleur en dur ; captures 360 et 1280 px, clair et sombre.
- Les tests existants restent verts à chaque tâche.

---

### Tâche 1 : données et configuration

**Fichiers :** `Models/Study/Skill.cs`, `CardState.cs`, `ReviewRating.cs` ; `Entities/Data/ReviewCard.cs`, `ReviewLog.cs`, `LearningFocus.cs` ; `Entities/Configurations/StudyConfiguration.cs` ; migration `AddStudy` ; `Api/Extensions/LearningOptions.cs`.

- [x] **Étape 1 :** entités et configuration EF.
  - `review_cards` : unicité (`user_id`, `item_id`, `skill`), index (`user_id`, `due`), clés étrangères vers `users` (suppression en cascade : supprimer son compte efface sa progression) et `items`.
  - `review_logs` : clé étrangère vers `review_cards` en cascade, aucune modification après écriture.
  - `learning_focus` : clé primaire `user_id`, `theme_id`, `level`.
  - Énumérations stockées en texte snake_case, comme le reste de la base.
- [x] **Étape 2 :** migration ; test : elle s'applique et crée les trois tables et leurs index.
- [x] **Étape 3 :** `LearningOptions` (section `Learning`) : `NewItemsPerDay` = 10, `MaxReviewsPerDay` = 100, `AcquiredDays` = 7, `MasteredDays` = 30, validées au démarrage (valeurs positives, `MasteredDays` > `AcquiredDays`).
- [x] **Étape 4 :** commit `feat(revision): cartes, journal des réponses et thème en cours en base`.

### Tâche 2 : planificateur FSRS

**Fichiers :** `tests/EnglishBridge.Tests/Fsrs/generate_reference.py`, `requirements.txt` (`fsrs==6.3.4`), `fsrs-reference.json` ; `Api/Services/Interfaces/IFsrsScheduler.cs`, `Api/Services/FsrsScheduler.cs`.

- [x] **Étape 1 : valeurs de référence.** Script Python qui rejoue avec py-fsrs 6.3.4 (`enable_fuzzing=False`, autres réglages par défaut) une douzaine de séquences fixées (notes et délais entre réponses : apprentissage, oubli, réapprentissage, révisions en avance et en retard, intervalle maximal) et écrit pour chaque réponse l'état, l'étape, la stabilité, la difficulté et l'échéance, plus les intervalles prévus pour chaque note. Le JSON produit est versionné ; le script et sa commande sont décrits en tête de fichier.
- [x] **Étape 2 : tests qui échouent** — chaque séquence de référence rejouée par `FsrsScheduler` : état et étape identiques, stabilité et difficulté à 1e-6 près, échéance à la seconde ; `PreviewIntervals` identique aux intervalles de référence.
- [x] **Étape 3 : implémenter** le portage (21 paramètres par défaut, rétention 0,9, étapes 1 min / 10 min, réapprentissage 10 min, intervalle maximal 36 500 jours, sans aléa). Pur : reçoit l'état de la carte et l'heure, renvoie le nouvel état et la ligne de journal.
- [x] **Étape 4 :** commit `feat(revision): planificateur FSRS conforme à py-fsrs 6.3.4`.

### Tâche 3 : vérification des réponses

**Fichiers :** `Api/Services/Interfaces/IAnswerChecker.cs`, `Api/Services/AnswerChecker.cs`.

- [x] **Étape 1 : tests qui échouent** (table de cas) — casse, espaces multiples, ponctuation finale, apostrophes typographiques, contractions dans les deux sens (*I'm* / *I am*, *don't* / *do not*, *it's* / *it is*), article initial facultatif pour un mot (*an apple* / *apple*), variantes à barre oblique dans le contenu (*color / colour*), mauvaise réponse refusée, réponse vide refusée.
- [x] **Étape 2 : implémenter** (normalisation, puis comparaison avec chaque forme acceptée de l'élément).
- [x] **Étape 3 :** commit `feat(revision): vérification tolérante des réponses`.

### Tâche 4 : session du jour

**Fichiers :** `Models/Study/StudyModels.cs`, `Models/Study/StudyErrorCodes.cs` ; `Api/Services/Interfaces/IStudySessionService.cs`, `Api/Services/StudySessionService.cs`.

- [x] **Étape 1 : tests qui échouent.**
  - Ordre : révisions dues d'abord, les plus en retard en premier, puis un élément nouveau.
  - Quotas : pas plus de 10 nouveaux ni de 100 révisions dans la journée ; une absence de plusieurs jours ne dépasse pas 100 ; le jour se compte dans le fuseau envoyé, UTC si absent ou inconnu.
  - Thème en cours : premier thème actif (ordre des domaines puis des thèmes) ayant des éléments jamais vus au niveau le plus bas restant ; le thème choisi passe d'abord, puis le parcours automatique reprend quand il est épuisé.
  - « Vu » : crée les deux cartes (« reconnaître » due tout de suite, « produire » dans 5 minutes) ; la carte « reconnaître » est l'étape suivante ; un deuxième « vu » ne crée rien.
  - Réponse : FSRS appliqué, journal écrit ; une carte notée À revoir revient dans la session ; carte non due → 409 `study.card_not_due` ; carte d'un autre apprenant → 404 `study.card_not_found`.
  - Contenu : élément supprimé, rejeté ou repassé « à vérifier » ignoré (ses cartes restent) ; thème inactif ignoré pour le nouveau contenu.
  - Fin : plus rien dû ni nouveau → « terminé », avec les compteurs du jour (cartes revues, nouveaux, taux de réussite).
- [x] **Étape 2 : implémenter.** L'étape renvoyée est une union : `present` (élément complet), `card` (carte, élément, compétence, intervalles prévus par note), `done`. `check` (produire) renvoie `correct` et la forme attendue, sans rien écrire.
- [x] **Étape 3 :** commit `feat(revision): file de la session du jour`.

### Tâche 5 : états des éléments et thème choisi

**Fichiers :** `Api/Services/Interfaces/IProgressService.cs`, `Api/Services/ProgressService.cs`, `Models/Study/ProgressModels.cs`.

- [x] **Étape 1 : tests qui échouent** — état par élément validé d'un thème, à partir de la plus faible stabilité de ses cartes : nouveau (aucune carte), en apprentissage (< 7 jours), acquis (≥ 7), maîtrisé (≥ 30) ; seuils lus dans la configuration ; seules les cartes de l'apprenant comptent. Thème choisi : enregistrement, remplacement, retour au parcours automatique ; thème inconnu ou inactif → 404.
- [x] **Étape 2 : implémenter.**
- [x] **Étape 3 :** commit `feat(revision): états des éléments et thème choisi`.

### Tâche 6 : API

**Fichiers :** `Controllers/StudyController.cs`, `Controllers/ThemesController.cs` (route `progress`), `ApiResponseExtensions.cs` (codes `study.*`), `tests/Controllers/StudyControllerTests.cs`.

- [x] **Étape 1 : tests qui échouent** — parcours complet sur PostgreSQL : session → présentation → vu → carte → réponse → … → terminé ; `check` sur une carte « produire » ; `PUT` puis `DELETE /api/study/focus` ; `GET /api/themes/{id}/progress`. Refus : 401 sans connexion, 403 pour l'IA, 404 sur la carte d'un autre apprenant, 409 sur une carte non due, 400 sur une note inconnue.
- [x] **Étape 2 : implémenter** (politique `Learner` ; le fuseau en paramètre `tz`).
- [x] **Étape 3 :** commit `feat(revision): routes de la session et de la progression`.

### Tâche 7 : écran de session

**Fichiers :** `core/api/study-models.ts`, `core/api/study-api.ts` ; `features/study/` (`study-module.ts`, `study-page`, `present-step`, `recognize-card`, `produce-card`, `session-summary`) ; `app-routing-module.ts` (`/session`, garde apprenant) ; `shared/icons.ts`.

- [x] **Étape 1 : tests qui échouent** — `StudyApi` (fuseau envoyé, routes) ; page : chargement de l'étape, présentation puis « Continuer », carte reconnaître (réponse cachée, « Voir la réponse », quatre notes avec leur intervalle), carte produire (juste → Bien par défaut ; fausse → bonne réponse et À revoir ; « J'avais bon » → Difficile), 409 → recharge l'étape, fin de session ; raccourcis Entrée et 1 à 4.
- [x] **Étape 2 : implémenter**, d'après la maquette (session et carte « produire ») : en-tête avec barre de progression et compteurs, une carte centrée, une seule action principale, mot anglais en police `word`, `app-listen-buttons` (pour « produire », seulement après la réponse), mascotte au bilan.
- [x] **Étape 3 :** commit `feat(revision): écran de session`.

### Tâche 8 : accueil et page d'un thème

**Fichiers :** `features/catalog/` (bandeau « Session du jour »), `features/theme/` (« Apprendre ce niveau », pastille d'état), `layout/nav-items.ts` (entrée « Session »).

- [x] **Étape 1 :** bandeau d'accueil : compteurs, « Commencer » ou « Reprendre », « Rien à réviser aujourd'hui » quand tout est fait ; tests.
- [x] **Étape 2 :** page d'un thème : bouton « Apprendre ce niveau » (thème choisi puis ouverture de la session) ; pastille d'état par élément ; tests.
- [x] **Étape 3 :** captures 360 et 1280 px, clair et sombre (accueil, présentation, reconnaître, produire juste et faux, bilan, thème) ; commit `feat(revision): session du jour à l'accueil et états des éléments`.

### Tâche 9 : vérification finale et documentation

- [x] Backend : build et tests verts ; frontend : `ng build` sans avertissement, `ng test`, `lint:styles`, `lint:templates`, `test:styles` verts.
- [x] `docs/BACKEND.md` : FSRS (référence py-fsrs, régénération des valeurs), configuration `Learning`. `docs/GLOSSARY.md` : session sans table, états d'un élément, thème en cours. `docs/ARCHITECTURE.md` : décision FSRS écrit dans le projet.
- [x] Spec passée en « Implémentée » ; feuille de route à jour ; PR vers `develop`.
