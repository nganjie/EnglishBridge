# Design — Système de design et nouvelle interface

Date : 2026-12-17
Statut : Brouillon
Branche : `feature/design-system`
Plan : `docs/plans/2026-12-17-design-system.md`

## Objectif

Donner à EnglishBridge l'identité visuelle validée sur la maquette (style clair et doux, cartes arrondies, boutons en pilule, pastilles d'icônes colorées, mascotte) et la construire comme un **système de design SCSS** : jetons, thèmes clair et sombre, fonctions, mixins et composants réutilisables. Changer une couleur, un arrondi ou un espacement se fait à un seul endroit et se répercute sur toute l'application.

Toutes les fonctionnalités suivantes (comptes, révision, tests, progression, profil) construisent leurs écrans avec ce système, sans réécrire de style de base.

## Problème / état actuel

- `src/styles/_tokens.scss` déclare des propriétés CSS à plat (`--color-primary`…) ; rien n'est vérifié à la compilation : une faute de frappe dans `var(--color-primay)` passe sans erreur.
- `src/styles/_controls.scss` contient tous les contrôles dans un seul fichier ; il n'y a ni fonctions ni mixins partagés en dehors des points de rupture.
- Les composants importent les points de rupture par chemin relatif (`@use '../../../styles/breakpoints'`).
- L'interface actuelle (accueil = catalogue, page d'un thème, administration) ne suit pas la maquette : pas de structure d'application (menu latéral, barre du haut, barre d'onglets mobile), pas de mascotte, pas de thème sombre.
- `docs/FRONTEND.md` (partie 2) fixe un arrondi maximal de 8 px et interdit tout dégradé : ces deux règles contredisent la maquette validée.

## Décisions (à valider avec le propriétaire)

| # | Question | Décision proposée |
| --- | --- | --- |
| DS1 | Deux couches de jetons ? | **Oui.** Les valeurs vivent dans des maps SCSS (vérifiées à la compilation) ; les valeurs qui changent selon le thème sont émises en propriétés CSS (`--eb-…`) générées en boucle à partir de ces maps. Les composants n'utilisent jamais une propriété CSS ni une couleur directement : ils passent par des fonctions (`ds.color(surface)`), qui lèvent une erreur de compilation pour un jeton inconnu. |
| DS2 | Jetons primitifs et jetons sémantiques ? | **Oui.** La palette brute (`violet-500`, `sun-400`…) n'est utilisée que dans les fichiers de thème. Les composants utilisent des rôles (`surface`, `text-muted`, `accent`, `cta`, `success-bg`…). Le thème sombre ne redéfinit que les rôles. |
| DS3 | Point d'entrée unique ? | **Oui : `@use 'ds';`** dans chaque composant, grâce à `stylePreprocessorOptions.includePaths: ["src/styles"]`. Plus aucun chemin relatif vers `styles/`. |
| DS4 | Primitives : classes globales ou composants Angular ? | **Les deux, chacun à sa place.** Les contrôles natifs (bouton, champ, interrupteur, contrôle segmenté, case à cocher, tableau, puce) restent des **classes globales posées sur l'élément HTML natif** (`<button class="btn btn--cta">`), pour garder l'accessibilité native et les formulaires réactifs. Les **blocs composés** (pastille d'icône, anneau de progression, carte statistique, mascotte, état vide, squelette, en-tête de page) sont des **composants Angular** de `shared/ui`. |
| DS5 | Structure de l'application (menu latéral, barre du haut, barre d'onglets mobile) | Un `LayoutModule` dans `app/layout/`, importé par `AppModule` : `app-shell` (menu latéral sur ordinateur, barre d'onglets en bas sur mobile), `app-topbar`. L'administration garde sa propre structure (`admin/layout`), restylée avec le même système. |
| DS6 | Polices | **Plus Jakarta Sans** (interface) et **Fraunces** (le mot anglais étudié), **auto-hébergées** avec les paquets `@fontsource-variable/*` : elles fonctionnent hors ligne dans la PWA et aucune requête ne part vers Google Fonts. |
| DS7 | Thème sombre | Livré dans cette fonctionnalité. Choix **Clair / Sombre / Automatique** (préférence du système par défaut), mémorisé dans `localStorage` (`eb.theme`) par un `ThemeService` (`core/theme/`) qui pose `data-theme` sur `<html>`. Il sera enregistré dans le profil côté serveur avec la fonctionnalité `comptes`. |
| DS8 | Vitrine des composants | Une page **`/design`**, disponible seulement en développement (route absente du build de production), qui affiche chaque composant dans tous ses états, en clair et en sombre. Pas de Storybook : pas de dépendance ni d'outil de plus. |
| DS9 | Garde-fou automatique | **Stylelint** (`stylelint-config-standard-scss`) lancé par `npm run lint:styles` et en CI : couleurs hexadécimales, `rgb()` et `!important` interdits hors de `src/styles/tokens/` et `src/styles/themes/`, `@use` obligatoirement avec espace de noms. |
| DS10 | Arrondis et dégradés | La règle « 8 px maximum, aucun dégradé » est remplacée : échelle d'arrondis `sm 10 px`, `md 14 px`, `lg 20 px`, `xl 24 px`, `pill 999 px` ; dégradés autorisés **uniquement** via les jetons `gradient(hero)` et `gradient(avatar)`, jamais en dur. Les orbes et taches floues restent interdits. |
| DS11 | Mascotte | Composant `app-mascot` en SVG, entrées `size` et `mood` (`happy`, `cheer`, `think`, `sad`). Elle accompagne : la carte « Reprendre » (happy), les questions (think), les bilans et tests réussis (cheer), le hors-ligne et les erreurs (sad). Jamais plus d'une mascotte par écran. |
| DS12 | Ordre de la feuille de route | `design-system` devient la fonctionnalité 4, suivie de `comptes` (5, inscription ouverte, rôles Apprenant / Admin, données de chaque apprenant), puis `revision-fsrs`. L'authentification sort de `mise-en-ligne`. |

## Périmètre

### A. Données

Aucune.

### B. Architecture SCSS

```
EnglishBridge.Web/src/styles/
├── ds/_index.scss            point d'entrée : @forward des modules ci-dessous ; n'émet aucun CSS
├── tokens/
│   ├── _palette.scss         couleurs brutes (maps par famille : ink, violet, sun, coral, mint, sky, neutral)
│   ├── _scale.scss           $spacing (échelle de 4 px), $radii, $font-sizes, $font-weights, $line-heights, $shadows, $z-index, $durations, $easings
│   └── _typography.scss      familles de polices et rôles de texte ($text-styles : display, title, heading, body, label, caption, word)
├── themes/
│   ├── _light.scss           map $theme-light : rôle sémantique → couleur de la palette
│   └── _dark.scss            map $theme-dark : mêmes clés, autres valeurs (contrôle à la compilation : mêmes clés que le clair)
├── tools/
│   ├── _functions.scss       color($role), space($n), radius($k), shadow($k), z($layer), duration($k), gradient($k)
│   ├── _mixins.scss          text($style), focus-ring, surface($elevation), interactive($role), touch-target, truncate($lines), visually-hidden, skeleton, reduced-motion
│   └── _breakpoints.scss     up($bp), below($bp), between($a, $b) (existant, déplacé)
├── base/
│   ├── _root.scss            génère :root (thème clair) et [data-theme='dark'] à partir des maps, en boucle @each
│   ├── _reset.scss
│   └── _typography.scss      @font-face via @fontsource, styles de texte de base
├── controls/                 une partielle par contrôle natif, construites sur les mixins
│   ├── _button.scss          .btn + modificateurs --cta, --primary, --ghost, --danger, --icon, --sm, --lg
│   ├── _field.scss           .field, .input, .input--with-icon, .field__error
│   ├── _switch.scss  _segmented.scss  _checkbox.scss  _chip.scss  _badge.scss
│   ├── _progress.scss        .progress (barre)
│   ├── _table.scss  _alert.scss  _toast.scss
└── utilities/_index.scss     quelques classes de mise en page (.stack, .cluster, .visually-hidden), pas de framework utilitaire
```

`src/styles.scss` ne fait qu'assembler : `base`, `controls`, `utilities`.

**Exemple dans un composant :**

```scss
@use 'ds';

.stat-card {
  @include ds.surface(raised);
  padding: ds.space(5);
  border-radius: ds.radius(lg);

  &__value {
    @include ds.text(title);
    color: ds.color(text);
  }

  @include ds.up(md) {
    padding: ds.space(6);
  }
}
```

`ds.color(text)` produit `var(--eb-color-text)` ; `ds.color(txt)` arrête la compilation avec le message « Jeton de couleur inconnu : txt ».

**Variantes générées par boucle** : les tons d'icônes et de puces (`violet`, `sun`, `coral`, `mint`, `sky`, `neutral`) sont décrits une fois dans une map `$tones` (fond, texte, icône) ; les modificateurs `.chip--mint`, `.badge--coral` et l'entrée `tone` des composants en sont générés. Ajouter une teinte = une ligne dans la map.

### C. Composants de `shared/ui` (déclarés et exportés par `SharedModule`)

| Composant | Rôle | Entrées principales |
| --- | --- | --- |
| `app-icon-tile` | Pastille d'icône colorée | `icon`, `tone`, `size` |
| `app-progress-ring` | Anneau de progression avec valeur au centre | `value`, `tone`, `size`, `label` |
| `app-stat-card` | Chiffre clé (cartes à réviser, mots acquis…) | `value`, `label`, `icon`, `tone`, `delta` |
| `app-state-chip` | État d'un mot (nouveau, en apprentissage, acquis, maîtrisé, à revoir) | `state` |
| `app-mascot` | Mascotte | `size`, `mood` |
| `app-empty-state` | État vide ou terminé avec action suivante | `mood`, `title`, contenu projeté |
| `app-error-state` | Erreur avec bouton « Réessayer » | `message`, sortie `retry` |
| `app-skeleton` | Bloc de chargement | `variant` (`line`, `circle`, `card`), `lines` |
| `app-page-header` | Titre de page, sous-titre, actions projetées | `title`, `subtitle` |
| `app-avatar` | Initiales sur pastille dégradée | `name`, `size` |
| `app-listen-buttons` | (existant) restylé | inchangées |
| `app-status-badge`, `app-paginator`, `app-confirm-dialog`, `app-lesson-preview` | (existants) restylés | inchangées |

Chaque composant gère ses états (chargement, désactivé, focus clavier) et a un test unitaire.

### D. Écrans

- **Structure** (`LayoutModule`) : menu latéral (Accueil, Parcours, Révisions, Tests, Progression, Mots enregistrés, Profil) et barre du haut (recherche, série de jours, avatar) sur ordinateur ; barre d'onglets à 5 entrées sur mobile. Les entrées des fonctionnalités pas encore livrées sont masquées.
- **Parcours** (catalogue actuel) : refait selon la maquette (filtres de niveau, cartes de domaine illustrées, progression masquée tant que `comptes` n'existe pas).
- **Thème** : bandeau, onglets Mots / Mini-cours, sélection du niveau, liste des mots avec puce d'état et écoute, liste des mini-cours.
- **Administration** : structure et pages (À valider, Organisation, Mots et expressions, Mini-cours, Journal, Import, Accès IA) restylées : la densité reste celle d'un outil.
- **Thème sombre** : bascule dans la barre du haut (provisoire, en attendant la page Profil).
- **`/design`** : vitrine des composants (DS8).

### E. MCP

Aucun changement.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Jeton inconnu dans un composant | La compilation échoue avec un message qui nomme le jeton |
| Thème sombre : clé manquante par rapport au clair | La compilation échoue (`@error` dans `_root.scss`) |
| Préférence « Automatique » et changement du thème du système | Le thème suit sans rechargement (`matchMedia`) |
| Mouvement réduit demandé par le système | Animations et transitions désactivées (`ds.reduced-motion`) |
| Police non chargée | Pile de repli système, sans décalage de mise en page notable (`font-display: swap`) |
| Écran de 360 px | Aucun débordement ; le menu latéral devient la barre d'onglets |

## Tests attendus

- **Compilation** : `ng build` passe ; un test de compilation SCSS (fichier de test avec un jeton inconnu) vérifie que l'erreur est bien levée.
- **Stylelint** : `npm run lint:styles` passe, ajouté à la CI.
- **Composants** : un test par composant de `shared/ui` (rendu, entrées, accessibilité : `aria-label`, rôle `progressbar`, etc.).
- **ThemeService** : préférence enregistrée, `data-theme` posé, mode automatique.
- **Écrans existants** : les tests actuels du catalogue, du thème et de l'administration restent verts.
- **Vérification visuelle** : captures en 360 px et 1280 px, en clair et en sombre, de chaque écran touché et de `/design`.

## Non-objectifs

- Les écrans des fonctionnalités à venir (connexion et inscription, session de révision, tests, progression, profil) : ils seront construits par leur fonctionnalité avec ce système.
- Angular Material ou une autre bibliothèque de composants complète.
- Un framework de classes utilitaires (Tailwind, etc.).
- La personnalisation des couleurs par l'utilisateur.

## Risques et limites connues

- La refonte touche tous les fichiers SCSS existants (environ 1 500 lignes) : elle se fait écran par écran, avec les tests existants comme filet.
- Les maps SCSS ne sont pas visibles dans les outils du navigateur : les propriétés `--eb-…` générées le sont, ce qui permet d'ajuster un thème en direct pendant le développement.
