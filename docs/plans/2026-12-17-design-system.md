# Système de design et nouvelle interface — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** construire le système de design SCSS (jetons, thèmes, fonctions, mixins, composants) et refaire les écrans existants selon la maquette validée.

**Architecture :** `src/styles/` devient une bibliothèque SCSS (`@use 'ds';`) qui n'émet de CSS que pour les variables de thème, la remise à zéro, les polices et les éléments natifs. Les composants de `shared/ui` et la structure de `app/layout/` sont construits dessus ; les écrans existants (parcours, thème, administration) les utilisent.

**Spec :** `docs/specs/2026-12-17-design-system-design.md`

**Branche :** `feature/design-system` (depuis `develop`)

**Stack concernée :** Angular 22 (NgModule, zoneless, signals) / Sass (module system) / Vitest / Stylelint.

## Écarts par rapport à la spec (décidés à la planification)

1. **Budget du bundle initial relevé à 600 kB (avertissement).** `@lucide/angular` est publié en un seul fichier : toutes les icônes utilisées, même par les modules chargés à la demande, atterrissent dans le bundle principal dès que la structure de l'application en utilise une. Environ 90 kB bruts de plus, mais 3 kB seulement une fois compressés (92 kB transférés au total).
2. **Budget de style par composant relevé à 10 kB (avertissement) / 16 kB (erreur).** Les contrôles sont des mixins inclus dans le SCSS de chaque composant (DS4, DS13) : leur CSS est recopié dans chaque composant qui les utilise au lieu d'être partagé par des classes globales. C'est le prix de « une classe par élément » ; la page thème, la plus chargée, pèse 8 kB bruts. Pour le limiter, les variantes ne recopient que leurs couleurs (`ds.button-variant`, `ds.alert-colors`).
3. **Vitrine exclue du build de production par remplacement de fichier**, pas par `environment` : `design/design-routes.ts` (liste vide) est remplacé en développement par `design-routes.development.ts`. Une condition sur `environment` laissait le module de la vitrine dans le build de production.

## Contraintes globales

- `docs/FRONTEND.md` : NgModule, OnPush, signals, `inject()`, `@lucide/angular`.
- Règle DS13 : **une classe par élément** (plus un modificateur au besoin), aucune classe utilitaire ; l'apparence vient des mixins `ds`.
- Aucune couleur, taille ou espacement en dur hors de `src/styles/tokens/` et `src/styles/themes/`.
- Les tests existants restent verts à chaque tâche.

---

### Tâche 1 : bibliothèque SCSS `ds`

**Fichiers :**
- Créer : `src/styles/ds/_index.scss`, `tokens/_palette.scss`, `tokens/_scale.scss`, `tokens/_typography.scss`, `themes/_light.scss`, `themes/_dark.scss`, `tools/_functions.scss`, `tools/_mixins.scss`, `controls/*.scss`
- Déplacer : `src/styles/_breakpoints.scss` → `tools/_breakpoints.scss`
- Modifier : `angular.json` (`stylePreprocessorOptions.includePaths: ["src/styles"]`)

**Interfaces :**
- Produit : `ds.color()`, `ds.space()`, `ds.radius()`, `ds.shadow()`, `ds.z()`, `ds.duration()`, `ds.gradient()`, `ds.tone()`, mixins `ds.text()`, `ds.surface()`, `ds.focus-ring`, `ds.interactive()`, `ds.skeleton`, `ds.reduced-motion`, `ds.up()`, `ds.below()`, contrôles `ds.button()`, `ds.icon-button()`, `ds.field()`, `ds.chip()`, `ds.badge()`, `ds.segmented()`, `ds.progress-bar()`, `ds.table()`, `ds.alert()`, `ds.toast()`.

- [ ] **Étape 1 :** jetons et thèmes en maps ; fonctions avec `@error` sur clé inconnue.
- [ ] **Étape 2 :** test de compilation (`scripts/check-ds.mjs`, compile un fichier avec `ds.color(nope)` via `sass` et vérifie l'erreur), lancé par `npm run test:styles`.
- [ ] **Étape 3 :** mixins et contrôles.
- [ ] **Étape 4 :** vérification ; commit `feat(design-system): bibliothèque SCSS ds`.

### Tâche 2 : base globale, polices et thème sombre

**Fichiers :**
- Créer : `src/styles/base/_root.scss` (variables générées, contrôle des clés du sombre), `_reset.scss`, `_typography.scss`, `_elements.scss` ; `src/app/core/theme/theme-service.ts` + test
- Modifier : `src/styles.scss`, `package.json` (`@fontsource-variable/plus-jakarta-sans`, `@fontsource-variable/fraunces`)
- Supprimer : `src/styles/_tokens.scss`, `src/styles/_controls.scss` (en fin de tâche 6, quand plus rien ne s'en sert)

- [ ] **Étape 1 : test qui échoue** — `ThemeService` : préférence `light | dark | system`, `localStorage` `eb.theme`, `data-theme` sur `<html>`, suivi de `matchMedia`.
- [ ] **Étape 2 : implémenter** ; base globale et polices.
- [ ] **Étape 3 :** vérification ; commit `feat(design-system): thèmes clair et sombre, polices`.

### Tâche 3 : composants de `shared/ui`

**Fichiers :** `shared/ui/` : `icon-tile`, `progress-ring`, `stat-card`, `state-chip`, `mascot`, `empty-state`, `error-state`, `skeleton`, `page-header`, `avatar` (chacun `.ts`, `.html`, `.scss`, `.spec.ts`) ; `shared-module.ts`.

- [ ] **Étape 1 : tests qui échouent** (rendu, entrées, attributs d'accessibilité).
- [ ] **Étape 2 : implémenter**, une classe par élément.
- [ ] **Étape 3 :** restyler `listen-buttons`, `status-badge`, `paginator`, `confirm-dialog`, `lesson-preview` avec `ds`.
- [ ] **Étape 4 :** vérification ; commit `feat(design-system): composants partagés`.

### Tâche 4 : structure de l'application

**Fichiers :** `src/app/layout/` (`layout-module.ts`, `shell`, `sidebar`, `topbar`, `tab-bar`) ; `app.html`, `app.scss`, `app-module.ts`.

- [ ] **Étape 1 :** test du shell (liens présents, entrée active, bascule de thème et d'accent).
- [ ] **Étape 2 : implémenter** : menu latéral (≥ `lg`), barre d'onglets (< `lg`) ; seules les entrées déjà disponibles sont affichées (Parcours, Administration).
- [ ] **Étape 3 :** vérification ; commit `feat(design-system): structure de l'application`.

### Tâche 5 : écrans apprenant

**Fichiers :** `features/catalog/*`, `features/theme/*`.

- [x] **Étape 1 :** Parcours selon la maquette (filtres de niveau, cartes de domaine illustrées, squelette, erreur, vide).
- [x] **Étape 2 :** Thème selon la maquette (bandeau, onglets Mots / Mini-cours, niveau, liste des mots, mini-cours).
- [x] **Étape 3 :** tests existants adaptés et verts ; commit `feat(design-system): écrans parcours et thème`.

### Tâche 6 : administration

**Fichiers :** `admin/layout/*` et les pages de `admin/`.

- [x] **Étape 1 :** structure d'administration selon la maquette (menu Contenu / Suivi).
- [x] **Étape 2 :** pages restylées avec les mixins (`ds.table`, `ds.button`…), densité d'outil conservée.
- [x] **Étape 3 :** suppression de `_tokens.scss` et `_controls.scss` ; tests verts ; commit `feat(design-system): administration`.

### Tâche 7 : vitrine `/design` et garde-fous

**Fichiers :** `src/app/design/` (module chargé seulement en développement via `environment`), `.stylelintrc.json`, `scripts/check-template-classes.mjs`, `package.json` (`lint:styles`, `lint:templates`, `test:styles`), `.github/workflows/ci.yml`.

- [x] **Étape 1 :** vitrine : chaque composant et contrôle dans ses états, bascule clair / sombre.
- [x] **Étape 2 :** Stylelint (couleurs en dur interdites hors jetons, `@use` avec espace de noms, pas de `!important`) et script des classes de gabarit (> 2 classes = échec).
- [x] **Étape 3 :** scripts ajoutés à la CI ; commit `chore(design-system): vitrine et garde-fous`.

### Tâche 8 : vérification finale et documentation

- [x] `ng build` : 0 erreur, 0 avertissement de budget ; `ng test` vert ; `lint:styles`, `lint:templates`, `test:styles` verts.
- [x] Captures 360 px et 1280 px, clair et sombre : parcours, thème, administration, `/design`.
- [x] `docs/FRONTEND.md` partie 2 réécrite : architecture SCSS, règle d'une classe par élément, nouvelle palette, arrondis, dégradés nommés, mascotte, thème sombre.
- [x] Spec passée en « Implémentée » ; feuille de route à jour ; PR vers `develop`.
