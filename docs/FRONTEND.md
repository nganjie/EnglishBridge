# Conventions frontend (Angular) et style de l'interface

> Les points marqués **(à valider)** dépendent des décisions ouvertes de la spec [`fondations`](specs/2026-12-16-fondations-design.md).

## Partie 1 — Code

### Structure

```
frontend/src/
├── app/
│   ├── app.ts / app.routes.ts / app.config.ts
│   ├── core/          singletons : intercepteurs HTTP, auth, service audio, gestion d'erreurs
│   ├── shared/        composants, directives et pipes réutilisables, sans dépendance à une fonctionnalité
│   │   └── ui/        briques d'interface (bouton, carte, bouton audio, bascule EN/FR…)
│   ├── features/      une fonctionnalité apprenant par dossier, chargée à la demande
│   │   ├── session/
│   │   ├── review/
│   │   ├── themes/
│   │   ├── tests/
│   │   └── dashboard/
│   └── admin/         espace d'administration, route /admin, chargé à la demande, gardé par rôle
├── styles/            jetons de design et styles globaux (voir partie 2)
└── environments/
```

Dans une fonctionnalité :

```
features/review/
├── review.routes.ts
├── data-access/       services HTTP et état de la fonctionnalité
├── pages/             composants routés (un par écran)
└── components/        composants propres à cette fonctionnalité
```

Règles de dépendance : `features/*` et `admin/` peuvent utiliser `core/` et `shared/` ; `shared/` n'importe jamais une fonctionnalité ; une fonctionnalité n'importe jamais une autre fonctionnalité (ce qui est partagé remonte dans `shared/`).

### Angular

- **Composants standalone (à valider)**, sans `NgModule`. Routes déclarées dans des fichiers `*.routes.ts`, chargées avec `loadChildren` / `loadComponent`.
- Application **sans zone.js** (zoneless, déjà le cas) : l'état d'un composant est porté par des **signals** (`signal`, `computed`, `input()`, `output()`), ce qui déclenche la mise à jour de l'affichage sans `markForCheck()`.
- `ChangeDetectionStrategy.OnPush` sur tous les composants.
- Injection avec `inject()`.
- Syntaxe de contrôle moderne : `@if`, `@for (… ; track …)`, `@switch`, `@defer`.
- Appels HTTP : `HttpClient` dans les services `data-access/` ; conversion en signal avec `toSignal()` ou `httpResource()` dans les composants. Pas d'abonnement manuel sans `takeUntilDestroyed()`.
- Formulaires : formulaires réactifs typés.

### Nommage

- Fichiers en kebab-case, selon le guide de style Angular actuel (sans suffixe `.component`) : `review-card.ts`, `review-card.html`, `review-card.scss`.
- Préfixe de sélecteur `app-`.
- Interfaces TypeScript des DTO dans `data-access/models.ts`, propriétés en **snake_case** identiques au JSON de l'API (pas de couche de conversion).

### Textes et langues

- Interface en **français**. Pas de bibliothèque d'internationalisation en V1 ; les libellés restent dans les gabarits.
- Tout texte anglais affiché (mot, exemple, explication) porte `lang="en"`, et le français `lang="fr"`. C'est nécessaire pour les lecteurs d'écran, pour la synthèse vocale et pour la césure.

### Audio

- Un seul service `core/audio` encapsule la Web Speech API et les enregistrements humains : choix de la voix, de l'accent, vitesse normale ou ralentie, file d'attente.
- Aucun composant n'appelle `speechSynthesis` directement : il passe par ce service, ce qui permettra de remplacer le moteur (Kokoro, Piper) sans toucher aux écrans.

## Partie 2 — Style de l'interface

### Principes

- **Mobile d'abord** : la session quotidienne se fait surtout au téléphone. Cible minimale : 360 px de large, zones tactiles d'au moins 44 × 44 px.
- **Calme et lisible** : une action principale par écran, beaucoup d'espace, pas de décoration superflue. L'attention va au mot anglais.
- Le **mot anglais** est l'élément le plus visible ; la traduction est secondaire, et masquable.

### Jetons de design

Toutes les valeurs visuelles passent par des propriétés CSS déclarées dans `styles/_tokens.scss`. Aucune couleur, taille de police ou espacement en dur dans un composant.

```scss
:root {
  /* Couleurs */
  --color-bg: #fafaf9;
  --color-surface: #ffffff;
  --color-text: #1c1917;
  --color-text-muted: #57534e;
  --color-primary: #1d4ed8;
  --color-success: #15803d;   /* bonne réponse, acquis */
  --color-warning: #b45309;   /* à revoir, à vérifier */
  --color-danger: #b91c1c;    /* erreur */
  --color-border: #e7e5e4;

  /* Typographie */
  --font-sans: system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
  --font-size-sm: 0.875rem;
  --font-size-md: 1rem;
  --font-size-lg: 1.25rem;
  --font-size-xl: 1.75rem;    /* mot étudié */

  /* Espacements (échelle de 4 px) */
  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 0.75rem;
  --space-4: 1rem;
  --space-6: 1.5rem;
  --space-8: 2rem;

  /* Formes */
  --radius-sm: 0.375rem;
  --radius-md: 0.75rem;
  --shadow-card: 0 1px 3px rgb(0 0 0 / 0.08);
}
```

Un thème sombre redéfinit ces mêmes variables sous `[data-theme="dark"]` ; les composants n'ont rien à changer.

### SCSS

- Styles propres au composant dans son `.scss` (encapsulation par défaut). Budget : 4 kB par composant (avertissement), 8 kB (erreur).
- Classes en kebab-case, avec un nommage de type BEM léger : `.review-card`, `.review-card__answer`, `.review-card--flipped`.
- Pas de `::ng-deep`, pas de `!important`.
- Mise en page avec Flexbox et Grid ; points de rupture définis dans `styles/_breakpoints.scss`.

### Bibliothèque de composants (à valider)

Proposition : **Angular CDK** (accessibilité, overlays, glisser-déposer pour l'ordre des thèmes) + composants maison dans `shared/ui`, plutôt qu'une bibliothèque complète comme Angular Material. L'interface est simple et doit rester légère pour la PWA.

### Accessibilité

- Contraste conforme WCAG AA (4,5:1 pour le texte).
- Tout est utilisable au clavier, avec un focus visible.
- Bouton audio : libellé explicite (`aria-label="Écouter « chair »"`).
- Les retours de correction (juste / faux) ne reposent pas sur la seule couleur : une icône ou un texte les accompagne.
