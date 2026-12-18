# Tableau de bord de progression — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** l'apprenant voit sur une page « Progression » son niveau, sa série de jours, ses chiffres des 30 derniers jours, ses mots, l'avancement de ses domaines, ses points faibles, l'historique de ses tests et le bilan de sa semaine.

**Architecture :** aucune nouvelle table. `DashboardService` lit l'historique de l'apprenant (`review_logs` joint à ses cartes, `test_results`) et le catalogue validé, puis délègue tous les calculs à une classe pure `DashboardCalculator` (jours dans le fuseau, série, record, temps plafonné, éléments devenus acquis, niveau actuel) testée seule. Le contrôleur `ProgressController` expose les lectures. Côté frontend, un nouveau `ProgressModule` (`/progression`) découpé en composants de section, graphiques en SVG fait maison.

**Spec :** `docs/specs/2026-12-18-tableau-de-bord-design.md`

**Branche :** `feature/tableau-de-bord` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core + PostgreSQL 16 / Angular 22 (NgModule, signals) / xUnit v3 / Vitest.

## Écarts par rapport à la spec (décidés à la planification)

1. **Historique lu en entier.** Le service lit toutes les réponses de l'apprenant (quelques colonnes) et calcule en mémoire : la série, le record et les jours dépendent du fuseau, que PostgreSQL ne peut pas recevoir proprement par requête EF. Pour un apprenant, quelques milliers de lignes par an ; la limite est notée dans la spec (risques).
2. **« Mes mots » sans chevauchement.** Un élément vu dont une carte est due maintenant est compté « à revoir », et seulement là ; les autres vont dans maîtrisés, acquis ou en apprentissage. La somme est le nombre d'éléments validés.
3. **Élément devenu acquis.** Le moment où la plus faible stabilité des cartes de l'élément (cartes déjà créées à ce moment) atteint le seuil « acquis » ; compté s'il tombe dans la période et que l'élément est encore acquis ou maîtrisé aujourd'hui.
4. **Niveau actuel.** On parcourt A1 → C2 : un niveau sous le niveau de départ est considéré acquis, un niveau sans contenu est sauté, un niveau avec contenu passe s'il a au moins `AcquiredShare` % d'éléments acquis ; on s'arrête au premier qui ne passe pas. Le niveau suivant est le premier niveau au-dessus qui a du contenu.
5. **Thème validé** au niveau N : test de fin de thème réussi à ce niveau et au moins `AcquiredShare` % des éléments de ce niveau acquis (même règle que `TestService`). Un domaine compte ses thèmes validés à au moins un niveau.
6. **Route légère pour l'accueil.** `GET /api/progress/summary?tz=` renvoie la série, « étudié aujourd'hui » et le nombre de mots acquis, pour le bandeau de l'accueil sans calculer toute la page.
7. **Historique des tests** sur `GET /api/tests/history` (le `GET /api/tests/{id}` existe déjà ; une liste sur `/api/tests` avec un filtre de type n'apporte rien, seuls les tests de fin de thème sont listés).
8. **Graphiques en HTML et CSS** (décidé à l'implémentation). L'histogramme et le calendrier sont des barres et des cases en `div` dimensionnées en pourcentage, plutôt qu'un SVG : même rendu, mise en page fluide sans calcul de coordonnées, couleurs par les jetons. Toujours sans bibliothèque, avec infobulle et tableau pour les lecteurs d'écran.
9. **Couleurs du calendrier.** Quatre rôles `heat-1` à `heat-4` (une seule teinte, violet) ajoutés aux deux thèmes ; la case vide garde `surface-muted`.

## Contraintes globales

- `docs/BACKEND.md` : uniquement `Controllers/`, `Services/` (+ `Interfaces/`), `Extensions/` dans l'API ; chaque service a son interface.
- Toute lecture filtre par l'apprenant connecté ; l'IA reçoit 403 (politique `Learner`).
- TDD pour les calculs et le service ; tests d'intégration sur PostgreSQL réel.
- Frontend : une classe par élément, styles par les mixins `ds`, aucune couleur en dur, 10 kB de styles par composant ; graphiques accessibles (tableau équivalent), captures 360 et 1280 px, clair et sombre.
- Les tests existants restent verts à chaque tâche.

---

### Tâche 1 : calculs purs

**Fichiers :** `Api/Services/DashboardCalculator.cs` ; tests `DashboardCalculatorTests.cs`.

- [x] **Étape 1 : tests qui échouent.**
  - Jour local d'un instant selon le fuseau (fuseau inconnu → UTC).
  - Série : aujourd'hui fait, aujourd'hui pas encore fait (série jusqu'à hier), trou d'un jour (0), record sur tout l'historique.
  - Temps : durées plafonnées à 60 s, passages plafonnés à 30 min, durée absente ignorée.
  - Éléments devenus acquis dans une période (franchissement du seuil, retombée puis remontée, élément redevenu en apprentissage aujourd'hui non compté).
  - Niveau actuel et niveau suivant (seuil, niveau de départ, niveau vide sauté, rien d'acquis).
- [x] **Étape 2 :** implémentation.
- [x] **Étape 3 :** commit `feat(progression): calculs du tableau de bord`.

### Tâche 2 : service et routes

**Fichiers :** `Models/Study/DashboardModels.cs` ; `Api/Services/Interfaces/IDashboardService.cs`, `Api/Services/DashboardService.cs` ; `Api/Controllers/ProgressController.cs` ; `TestService`/`ITestService` (historique) ; `TestsController` ; enregistrement DI.

- [x] **Étape 1 : tests qui échouent** (PostgreSQL).
  - Tableau de bord : chiffres de la période et de la précédente, cartes par jour (session seulement), taux de réussite, nouveaux mots, temps, série et calendrier (réponses et tests terminés ; mini-quiz passé ignoré), mes mots, niveaux, bilan de la semaine, moyenne des mini-quiz.
  - Données d'un autre apprenant jamais comptées ; élément rejeté sorti des totaux.
  - Domaines : avancement par domaine et thème, niveaux validés ; thème ou domaine inactif absent.
  - Points faibles : tri par erreurs puis oublis, 10 au plus, 30 jours.
  - Historique : tests de fin de thème terminés, du plus récent, paginé.
  - API : 401 sans compte, 403 pour l'IA.
- [x] **Étape 2 :** implémentation.
- [x] **Étape 3 :** commit `feat(progression): API du tableau de bord`.

### Tâche 3 : frontend — données et page

**Fichiers :** `core/api/progress-models.ts`, `progress-api.ts` (+ spec) ; `features/progress/` (`ProgressModule`, `progress-page`, composants de section) ; route `progression` ; `layout/nav-items.ts` ; icônes.

- [x] **Étape 1 :** lire le skill dataviz ; client API et tests.
- [x] **Étape 2 :** page : en-tête (série), bilan de la semaine, chiffres clés avec évolution, histogramme 30 jours (SVG, infobulle, tableau pour lecteurs d'écran), mes mots, régularité (calendrier 12 semaines, record), niveaux.
- [x] **Étape 3 :** domaines et thèmes dépliables (lien vers le thème au bon niveau), points faibles, historique des tests paginé.
- [x] **Étape 4 :** états vide, chargement, erreur ; entrée de menu « Progression ».
- [x] **Étape 5 :** tests (données, vide, erreur, histogramme et tableau, dépliage, menu) ; commit `feat(progression): page Progression`.

### Tâche 4 : accueil

- [x] **Étape 1 :** le bandeau « Session du jour » affiche la série et les mots acquis (`/api/progress/summary`) ; tests.
- [x] **Étape 2 :** commit `feat(progression): série et mots acquis sur l'accueil`.

### Tâche 5 : vérification finale

- [x] **Étape 1 :** build sans avertissement, tests backend et frontend, `lint:styles`, `lint:templates`, `test:styles`.
- [x] **Étape 2 :** parcours réel dans un navigateur (compte neuf, compte avec historique), captures 360 et 1280 px, clair et sombre.
- [x] **Étape 3 :** documentation (`GLOSSARY`, `BACKEND`, `FRONTEND` si besoin), spec « Implémentée », plan coché ; PR vers `develop`.
