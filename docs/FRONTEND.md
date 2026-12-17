# Conventions frontend (Angular) et style de l'interface

> La partie 2 s'applique à **chaque écran** construit ou modifié.

## Partie 1 — Code

### Structure

```
EnglishBridge.Web/src/
├── app/
│   ├── app.ts / app.html / app.scss    composant racine
│   ├── app-module.ts                   AppModule : providers globaux (zoneless, HttpClient, intercepteurs)
│   ├── app-routing-module.ts           routes racine, chargement à la demande des modules de fonctionnalité
│   ├── core/          services singletons (providedIn: 'root') : intercepteurs HTTP, auth, audio, gestion d'erreurs ; pas de module
│   ├── shared/
│   │   ├── shared-module.ts            déclare et exporte les briques réutilisables
│   │   └── ui/        briques d'interface (bouton, carte, bouton audio, bascule EN/FR…)
│   ├── features/      un module de fonctionnalité apprenant par dossier, chargé à la demande
│   │   ├── catalog/   accueil : domaines et thèmes
│   │   ├── theme/     contenu d'un thème par niveau
│   │   ├── session/
│   │   ├── review/
│   │   ├── tests/
│   │   └── dashboard/
│   └── admin/         AdminModule, route /admin, chargé à la demande, gardé par rôle
├── styles/            jetons de design et styles globaux (voir partie 2)
└── environments/
```

Dans une fonctionnalité :

```
features/review/
├── review-module.ts           ReviewModule : déclare les composants de la fonctionnalité, importe SharedModule
├── review-routing-module.ts   RouterModule.forChild(routes)
├── data-access/       services HTTP et état de la fonctionnalité
├── pages/             composants routés (un par écran)
└── components/        composants propres à cette fonctionnalité
```

Règles de dépendance : `features/*` et `admin/` peuvent utiliser `core/` et `shared/` ; `shared/` n'importe jamais une fonctionnalité ; une fonctionnalité n'importe jamais une autre fonctionnalité (ce qui est partagé remonte dans `shared/`).

### Angular

- **Application organisée en `NgModule`**, pas en composants standalone. Les schematics gardent `"standalone": false` : chaque composant, directive ou pipe est **déclaré** dans exactement un module.
- **Un module par fonctionnalité** (`ReviewModule`) avec son module de routage (`ReviewRoutingModule`, `RouterModule.forChild`), chargé à la demande depuis `AppRoutingModule` : `loadChildren: () => import('./features/review/review-module').then(m => m.ReviewModule)`.
- **`SharedModule`** déclare et exporte les briques de `shared/ui`, et réexporte `CommonModule`, `ReactiveFormsModule` et les icônes Lucide utilisées (liste `ICONS` de `shared-module.ts`, à compléter à chaque nouvelle icône). Chaque module de fonctionnalité l'importe. Il ne fournit aucun service.
- **Pas de `CoreModule`** : les services de `core/` sont `providedIn: 'root'` ; les providers globaux (`provideZonelessChangeDetection`, `provideHttpClient(withInterceptors(...))`) sont dans `AppModule`.
- Un module de fonctionnalité n'importe jamais un autre module de fonctionnalité.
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

- `core/audio/speech-service.ts` (`SpeechService`) encapsule la Web Speech API et les enregistrements humains : choix de la voix selon l'accent (la plus naturelle disponible), vitesse normale ou ralentie (`SLOW_RATE` = 0,7), une seule lecture à la fois (`playing` donne la clé en cours ; relancer la même clé arrête). Un enregistrement humain est joué à vitesse normale ; s'il échoue, la synthèse prend le relais sans message.
- `core/audio/accent-service.ts` (`AccentService`) : accent `en-GB` par défaut ou `en-US`, mémorisé dans `localStorage` (`eb.accent`), réglé par la bascule UK / US de l'en-tête.
- Aucun composant n'appelle `speechSynthesis` ni `Audio` directement : tout passe par `SpeechService`, qui reçoit le navigateur par le jeton `SPEECH_PLATFORM`. Le moteur (Kokoro, Piper) pourra changer sans toucher aux écrans, et les tests fournissent `FakeSpeechPlatform` (`core/audio/speech-testing.ts`).
- Pour écouter un texte anglais, utiliser `<app-listen-buttons [text]="…" [humanAudioUrl]="…" />` (`SharedModule`) : boutons « Écouter » et « Écouter lentement », état de lecture visible, désactivés avec infobulle si l'appareil n'a aucune voix anglaise. Jamais de lecture automatique (Safari l'interdit sans action de l'utilisateur).

## Partie 2 — Style de l'interface

### Public et ton

- L'apprenant revient **chaque jour, 20 à 30 minutes, surtout sur téléphone**. L'interface doit être calme, prévisible et rapide à enchaîner : on ouvre l'application, on fait sa session, on voit où on en est.
- **Côté apprenant : aéré et centré.** Une action principale par écran. Le **mot anglais** est l'élément le plus visible ; la traduction est secondaire et masquable.
- **Côté administration : dense et utilitaire.** File de validation, tableaux d'éléments, journal des actions : interfaces faites pour parcourir, comparer et agir par lot (sélection multiple, filtres, tri), sans grandes marges ni composition décorative.
- **Pas de page d'accueil marketing** : le premier écran est l'expérience réelle, c'est-à-dire la session du jour (ou le tableau de bord si elle est terminée).
- Les parcours courants s'enchaînent sans impasse : d'une révision au mini-cours, d'une erreur à l'élément concerné, d'un thème à sa révision, avec un retour toujours évident.

### Mobile d'abord

- Cible minimale : 360 px de large. Zones tactiles d'au moins 44 × 44 px.
- Chaque écran est vérifié sur mobile **et** sur ordinateur avant d'être considéré comme terminé.

### Choisir le bon contrôle

| Besoin | Contrôle |
| --- | --- |
| Réglage oui / non (afficher la traduction, lecture automatique) | Interrupteur ou case à cocher |
| Choix d'un mode parmi quelques-uns (EN / FR / les deux, accent UK / US, vitesse normale / ralentie) | Contrôle segmenté |
| Valeur numérique (durée de session, plafond de révisions, seuils) | Champ numérique ou stepper ; curseur si la précision importe peu |
| Choix dans une liste longue (thème, niveau, domaine) | Menu déroulant |
| Vues d'un même objet (éléments / mini-cours / exercices d'un thème) | Onglets |
| Commande claire (Vérifier, Valider, Enregistrer) | Bouton texte, ou icône + texte |
| Outil ou geste universel | Bouton icône seule |

### Icônes

- Bibliothèque unique : **Lucide**, paquet officiel `@lucide/angular` (l'ancien `lucide-angular` ne supporte pas Angular 22). Une icône s'écrit `<svg lucideCircleCheck aria-hidden="true"></svg>` ; son composant (`LucideCircleCheck`) est déclaré dans la liste `ICONS` de `SharedModule`. Pas de SVG dessiné à la main quand une icône Lucide existe.
- **Icône seule** pour les gestes universels : écouter (`volume-2`), ralentir (`snail`), suivant / précédent, fermer, modifier, supprimer, rechercher, filtrer, télécharger, annuler / rétablir. Chaque bouton icône a un `aria-label` explicite et une infobulle au survol sur ordinateur.
- **Icône + texte** pour les actions qui engagent la progression ou le contenu : « Vérifier », « Je savais », « À revoir », « Valider », « Rejeter ». Sur téléphone il n'y a pas de survol : une mauvaise interprétation fausserait la note de révision ou validerait un contenu par erreur.
- Pas de rectangle arrondi avec du texte là où un symbole familier suffit.

### Cartes et mise en page

- Les cartes sont réservées aux **éléments répétés** (une carte de révision, un thème dans une liste, un élément dans la file de validation), aux **modales** et aux **outils réellement encadrés** (la carte de révision en session).
- **Jamais de carte dans une carte.** Les sections de page ne sont pas des cartes flottantes : ce sont des bandes pleine largeur ou des zones sans cadre, avec un contenu de largeur contrainte.
- Arrondi des cartes et contrôles : **8 px maximum**.
- Les éléments de format fixe (carte de révision, grille d'exercice, barre d'outils, boutons icône, compteurs, tuiles) ont des **dimensions stables** (`aspect-ratio`, pistes de grille, `min`/`max`) : révéler une réponse, charger un audio ou afficher un état de chargement ne fait pas bouger la mise en page.
- Mise en page avec Flexbox et Grid ; points de rupture définis dans `styles/_breakpoints.scss` (`bp.up(md)` au-dessus, `bp.below(lg)` strictement en dessous).
- Les contrôles de base (`.btn`, `.icon-button`, `.field`, `.input`, `.switch`, `.segmented`, `.checkbox`, `.table`, `.table-scroll`, `.alert`, `.alert--warning`) sont des classes globales de `styles/_controls.scss`, posées sur les éléments HTML natifs. Un composant ne redéfinit pas ces contrôles ; il ne style que sa propre mise en page.
- Un tableau large est placé dans `.table-scroll` : il défile horizontalement sur mobile au lieu d'élargir la page, et ses cellules ne coupent jamais un mot en deux. Un tableau à nombreuses colonnes fixe un `min-width` pour ne pas écraser ses colonnes sur téléphone.

### Typographie

- Pas de taille de police liée à la largeur de l'écran (`vw`) ; tailles fixes par jeton, ajustées aux points de rupture si besoin.
- Espacement des lettres à **0**, jamais négatif.
- Taille adaptée au conteneur : la grande taille (`--font-size-xl`) est réservée au mot étudié ; titres plus petits et plus serrés dans les panneaux, listes, barres latérales et tableaux de l'administration.
- Le texte tient toujours dans son conteneur sur tous les écrans : retour à la ligne si nécessaire, et `overflow-wrap: anywhere` pour qu'un mot long (expression, URL) ne déborde pas. Aucun texte ne recouvre un autre élément.

### Couleurs

- Palette neutre (fond blanc cassé, texte presque noir) + **une couleur d'accent** (bleu) + couleurs d'état (vert : juste / acquis, orange : à revoir / à vérifier, rouge : erreur).
- Pas de palette dominée par une seule famille de teintes (violet, bleu nuit, beige, brun), pas de dégradés décoratifs, pas d'orbes ni de taches floues en arrière-plan. Vérifier l'ensemble des couleurs utilisées avant de terminer un écran.
- Un état (juste / faux, validé / à vérifier) n'est jamais porté par la seule couleur : une icône ou un texte l'accompagne.

### Textes à l'écran

- **Aucun texte qui décrit l'application** : pas de « Cliquez ici pour écouter », pas de paragraphe expliquant l'écran ou ses raccourcis. Les libellés, icônes et infobulles suffisent.
- Ce qui **n'est pas** de l'aide à l'interface et reste donc affiché : les mini-cours, les consignes d'exercice, les corrections et les explications d'erreurs. C'est le contenu pédagogique.
- États vides utiles : une liste vide propose l'action suivante (« Aucun élément à vérifier » + lien vers la session du jour), sans illustration décorative.

### Images

- Seulement là où elles servent l'apprentissage : **photo réelle** pour un objet concret (*a chair, a spoon*), **icône claire** pour une notion représentable (*morning, rain*), et dans les exercices d'association image / mot.
- L'image montre la chose elle-même : pas d'image sombre, floue, recadrée à l'excès ou d'ambiance. Format stable (`aspect-ratio`) pour éviter les sauts de mise en page.
- Aucune image décorative dans l'interface.

### Composants complets

Chaque composant livré gère tous les états qu'un utilisateur attend : chargement, vide, erreur (avec possibilité de réessayer), désactivé, focus clavier, et pour l'audio : lecture en cours, voix indisponible.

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
  --font-size-xl: 1.75rem;    /* mot étudié uniquement */
  --letter-spacing: 0;

  /* Espacements (échelle de 4 px) */
  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 0.75rem;
  --space-4: 1rem;
  --space-6: 1.5rem;
  --space-8: 2rem;

  /* Formes */
  --radius-sm: 0.25rem;       /* 4 px : champs, petits boutons */
  --radius-md: 0.5rem;        /* 8 px : cartes, modales — maximum */
  --shadow-card: 0 1px 3px rgb(0 0 0 / 0.08);

  /* Tailles fixes */
  --touch-target: 2.75rem;    /* 44 px */
}
```

Un thème sombre redéfinit ces mêmes variables sous `[data-theme="dark"]` ; les composants n'ont rien à changer.

### SCSS

- Styles propres au composant dans son `.scss` (encapsulation par défaut). Budget : 4 kB par composant (avertissement), 8 kB (erreur).
- Classes en kebab-case, avec un nommage de type BEM léger : `.review-card`, `.review-card__answer`, `.review-card--flipped`.
- Pas de `::ng-deep`, pas de `!important`.

### Bibliothèque de composants

**Angular CDK** (accessibilité, overlays, menus, glisser-déposer pour l'ordre des thèmes) + **`@lucide/angular`** pour les icônes + composants maison dans `shared/ui`. Pas de bibliothèque complète comme Angular Material : l'interface est simple et doit rester légère pour la PWA.

### Accessibilité

- Contraste conforme WCAG AA (4,5:1 pour le texte).
- Tout est utilisable au clavier, avec un focus visible.
- Bouton audio : libellé explicite (`aria-label="Écouter « chair »"`).

### Vérification avant de terminer un écran

- [ ] Captures sur mobile (360 px) et ordinateur (1280 px et plus) : aucun débordement, aucun chevauchement, rien de coupé.
- [ ] Tous les états du composant affichés au moins une fois (chargement, vide, erreur).
- [ ] Navigation au clavier et focus visibles.
- [ ] Aucune valeur visuelle en dur hors des jetons.
- [ ] Serveur de développement lancé et URL communiquée pour essai.
