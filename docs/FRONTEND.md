# Conventions frontend (Angular) et style de l'interface

> La partie 2 s'applique à **chaque écran** construit ou modifié.

## Partie 1 — Code

### Structure

```
EnglishBridge.Web/src/
├── app/
│   ├── app.ts / app.html               composant racine (<router-outlet />)
│   ├── app-module.ts                   AppModule : providers globaux (zoneless, HttpClient, intercepteurs)
│   ├── app-routing-module.ts           routes racine, chargement à la demande des modules de fonctionnalité
│   ├── layout/        LayoutModule : structure de l'espace apprenant (Shell, menu, réglages rapides)
│   ├── core/          services singletons (providedIn: 'root') : intercepteurs HTTP, auth, audio, gestion d'erreurs ; pas de module
│   ├── shared/
│   │   ├── shared-module.ts            déclare et exporte les briques réutilisables
│   │   └── ui/        briques d'interface (bouton, carte, bouton audio, bascule EN/FR…)
│   ├── features/      un module de fonctionnalité apprenant par dossier, chargé à la demande
│   │   ├── catalog/   accueil : domaines et thèmes
│   │   ├── theme/     contenu d'un thème par niveau
│   │   ├── study/     session du jour
│   │   ├── practice/  page « Réviser » (/reviser) : révision à la demande
│   │   ├── tests/     page « Tests » (/tests), positionnement (/tests/positionnement), passage d'un test (/tests/:id)
│   │   └── dashboard/
│   ├── admin/         AdminModule, route /admin, chargé à la demande, gardé par rôle ; sa propre structure
│   └── design/        vitrine /design du système de design (développement seulement)
├── styles/            système de design SCSS « ds » (voir partie 2)
└── environments/
```

**Adresse de l'API** : les services construisent leurs URL à partir de `environment.apiBaseUrl` (`/api` par défaut, relayé par `proxy.conf.json` en développement). En production, l'API est sur son propre sous-domaine : la configuration `production` remplace `environment.ts` par `environment.prod.ts`, qui contient son adresse (spec `environnement-prod`).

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

### Session

- `core/auth/AuthService` tient la session : le jeton JWT (2 jours) est gardé sous la clé `eb_session`, dans `localStorage` avec « Rester connecté », sinon dans `sessionStorage`. Aucun cookie.
- Renouvellement : au démarrage (`provideAppInitializer` dans `AppModule`) et par minuterie, quand il reste moins d'un jour (`RENEW_BEFORE_MS`). Des appels simultanés partagent un seul renouvellement. Un 401 (`authInterceptor`) ferme la session et renvoie vers `/connexion?returnUrl=…`.
- Gardes : `learnerGuard` (espace apprenant ; un mot de passe temporaire envoie d'abord vers `/nouveau-mot-de-passe`), `adminGuard` (`/admin`), `guestGuard` (connexion, inscription).
- L'interface n'affiche que ce que le rôle permet (entrée Administration réservée à un admin) ; l'API reste seule juge de l'accès.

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
- `core/push/push-service.ts` (`PushService`) abonne cet appareil aux notifications par `SwPush` du service worker Angular (actif seulement en production, `ngsw-config.json`) et l'enregistre auprès de l'API. Le clic sur une notification est géré par le service worker (action `navigateLastFocusedOrOpen` envoyée par l'API). Les tests fournissent `provideFakeSwPush()` (`core/push/push-testing.ts`).
- Le site est installable : `public/manifest.webmanifest` et les icônes de `public/icons/`. Le Nginx du conteneur web ne garde jamais en cache `ngsw-worker.js`, `ngsw.json` ni le manifeste.
- `core/audio/recognition-service.ts` (`RecognitionService`) encapsule la reconnaissance vocale du navigateur (Web Speech API), dans l'accent choisi, 3 transcriptions au plus ; elle arrête la lecture audio avant d'écouter. Le navigateur est fourni par le jeton `RECOGNITION_PLATFORM` ; les tests utilisent `provideFakeRecognition()` (`core/audio/recognition-testing.ts`).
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

- Bibliothèque unique : **Lucide**, paquet officiel `@lucide/angular` (l'ancien `lucide-angular` ne supporte pas Angular 22). Une icône s'écrit `<svg lucideCircleCheck aria-hidden="true"></svg>` ; son composant (`LucideCircleCheck`) est déclaré dans la liste `ICONS` de `shared/icons.ts`. Une icône choisie par une donnée (domaine, entrée de menu) s'écrit `<svg [lucideIcon]="nom">` : son composant doit figurer dans `NAMED_ICONS`, registre fourni par `SharedModule` et `LayoutModule` (`provideNamedIcons()`). Pas de SVG dessiné à la main quand une icône Lucide existe.
- Chaque icône Lucide, même importée par un module chargé à la demande, s'ajoute au bundle initial (budget de 600 ko) : réutiliser une icône déjà déclarée avant d'en ajouter une.
- **Icône seule** pour les gestes universels : écouter (`volume-2`), ralentir (`snail`), suivant / précédent, fermer, modifier, supprimer, rechercher, filtrer, télécharger, annuler / rétablir. Chaque bouton icône a un `aria-label` explicite et une infobulle au survol sur ordinateur.
- **Icône + texte** pour les actions qui engagent la progression ou le contenu : « Vérifier », « Je savais », « À revoir », « Valider », « Rejeter ». Sur téléphone il n'y a pas de survol : une mauvaise interprétation fausserait la note de révision ou validerait un contenu par erreur.
- Pas de rectangle arrondi avec du texte là où un symbole familier suffit.

### Cartes et mise en page

- Les cartes sont réservées aux **éléments répétés** (une carte de thème, un mot dans une liste, une ligne de la file de validation), aux **modales** et aux **outils réellement encadrés** (la carte de révision en session).
- **Jamais de carte dans une carte.** Les sections de page ne sont pas des cartes flottantes : ce sont des zones sans cadre, avec un contenu de largeur contrainte (`ds.page-container`).
- **Arrondis** par l'échelle `ds.radius()` : `sm` 10 px (petits contrôles), `md` 14 px (champs, alertes), `lg` 20 px (cartes), `xl` 24 px (bandeaux), `pill` (boutons, puces, contrôles segmentés).
- Les éléments de format fixe (carte de révision, boutons icône, compteurs, tuiles, anneaux) ont des **dimensions stables** (`aspect-ratio`, pistes de grille, `min`/`max`) : révéler une réponse, charger un audio ou afficher un chargement ne fait pas bouger la mise en page.
- Mise en page avec Flexbox et Grid ; points de rupture `ds.up(md)` (à partir de), `ds.below(lg)` (strictement en dessous), `ds.between()`.
- **Structure** : l'espace apprenant a un menu latéral à partir de `lg` et, en dessous, un en-tête compact et une barre d'onglets en bas (`LayoutModule`). L'administration a sa propre structure (menu Contenu / Suivi, retour à l'application).
- Un tableau large est placé dans un conteneur `ds.table-scroll` : il défile horizontalement sur mobile au lieu d'élargir la page. Un tableau à nombreuses colonnes fixe un `min-width` (`ds.table(52rem)`).

### Typographie

- **Plus Jakarta Sans** pour l'interface, **Fraunces** (à empattements) pour le mot anglais étudié (styles `word` et `word-sm`). Polices hébergées avec l'application (`@fontsource-variable`), disponibles hors ligne.
- Styles nommés seulement, par `@include ds.text(style)` : `display`, `title`, `heading`, `subheading`, `body`, `body-strong`, `label`, `caption`, `overline`, `stat`, `word`, `word-sm`.
- Pas de taille de police liée à la largeur de l'écran (`vw`). Espacement des lettres à **0**, jamais négatif.
- Taille adaptée au conteneur : `display` et `word` pour le mot étudié et les vrais titres de page ; titres plus petits dans les panneaux, listes, barres latérales et tableaux.
- Le texte tient toujours dans son conteneur sur tous les écrans (retour à la ligne, `overflow-wrap: anywhere` pour un mot long). Aucun texte ne recouvre un autre élément.

### Couleurs

- Fond gris très clair, cartes blanches, texte encre. **Accent violet** (navigation, sélection, mascotte), **jaune soleil** pour l'action principale (CTA), **corail** pour la série et les erreurs douces, **menthe** pour le juste et l'acquis, **ciel** pour l'information.
- Les **teintes** (`'violet'`, `'sun'`, `'coral'`, `'mint'`, `'sky'`, `'neutral'`, toujours entre guillemets en SCSS) colorent pastilles, puces et catégories : `ds.tone('mint', bg)`, `@include ds.tone('sky')`, ou `@include ds.tone-variants` pour générer les `[data-tone='…']`.
- **Deux dégradés nommés seulement** : `hero` (bandeau de thème, carte « Reprendre ») et `avatar`, par `ds.gradient()` / `@include ds.hero`. Pas d'autre dégradé, pas d'orbes ni de taches floues.
- Un état (juste / faux, validé / à vérifier) n'est jamais porté par la seule couleur : une icône ou un texte l'accompagne.
- **Graphiques** (page Progression) : sans bibliothèque, en `div` dimensionnées en pourcentage. Une seule série = une seule teinte (`accent`), pas de légende ; une intensité = une teinte du clair au foncé (rôles `heat-1` à `heat-4`) ; une répartition reprend les couleurs des puces d'état, avec une légende chiffrée. Chaque graphique a une infobulle ou un `title` par valeur et un équivalent pour les lecteurs d'écran (tableau masqué ou `aria-label`).

### Mascotte

Une bulle de dialogue violette (`<app-mascot [mood]="…">`, humeurs `happy`, `cheer`, `think`, `sad`) parle à l'apprenant : accueil, félicitations, états vides et erreurs (`app-empty-state`, `app-error-state`). Elle n'apparaît pas dans l'administration, sauf comme marque.

### Thème sombre

Clair, sombre ou réglage de l'appareil (`ThemeService`, mémorisé dans le navigateur, attribut `data-theme` sur `<html>`). Les deux thèmes définissent les **mêmes rôles** ; un composant n'écrit jamais de règle propre au thème sombre.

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

### Système de design SCSS (`ds`)

Chaque fichier SCSS de composant commence par `@use 'ds';` (chemin résolu par `stylePreprocessorOptions.includePaths`). Organisation de `src/styles/` :

| Dossier | Rôle |
| --- | --- |
| `tokens/` | Valeurs brutes en maps SCSS : palette, espacements, arrondis, ombres, couches, durées, tailles, polices et styles de texte. |
| `themes/` | `_light.scss`, `_dark.scss` : chaque **rôle** (`surface`, `text-muted`, `accent`, `cta`, `danger-soft`, `tone-mint-bg`…) pointe vers une couleur de la palette. Mêmes clés obligatoires dans les deux thèmes (vérifié à la compilation). |
| `tools/` | Fonctions d'accès (`ds.color(role)`, `ds.tone(t, part)`, `ds.space(n)`, `ds.radius()`, `ds.shadow()`, `ds.z()`, `ds.duration()`, `ds.size()`, `ds.gradient()`, `ds.font()`), mixins généraux (`text`, `surface`, `focus-ring`, `transition`, `truncate`, `visually-hidden`, `skeleton`, `hero`, `page-container`) et points de rupture. |
| `controls/` | Une partielle par contrôle, en mixins : `button($variant, $size)`, `button-variant`, `icon-button`, `field`, `field-label`, `field-error`, `chip`, `filter-chip`, `badge`, `segmented`, `segmented-strong`, `progress-bar`, `switch`, `checkbox`, `table`, `table-scroll`, `alert`, `alert-variants`, `toast`. |
| `base/` | Seul CSS global : variables des thèmes (`--eb-color-<rôle>`, générées par boucle), remise à zéro, polices, et style des éléments natifs `input`, `select`, `textarea`, case à cocher, `input[role=switch]`. |

- **Clé inconnue = erreur de compilation** : `ds.color(textmuted)` ou `ds.space(9)` arrêtent le build avec la liste des valeurs possibles (`npm run test:styles` le vérifie).
- **Aucune valeur visuelle en dur** dans un composant : ni couleur (hexadécimale, `rgb()`, nommée), ni police. Stylelint le refuse hors de `tokens/` et `themes/`.
- **Changer l'apparence** = changer un jeton ou un rôle de thème ; **ajouter une teinte** = une ligne dans la palette et une dans chaque thème : puces, pastilles et variantes suivent par boucle.

### Une classe par élément

Pas de classes utilitaires : on ne recrée pas Tailwind. Un élément porte **une classe** à son nom (BEM : `.theme-card`, `.theme-card__title`) **et au plus un modificateur** (`.row--domain`). Son apparence vient des mixins inclus dans le SCSS du composant :

```html
<a class="theme-card" [routerLink]="…">…</a>
```

```scss
.theme-card {
  @include ds.surface(raised, lg);
  @include ds.focus-ring;
}
```

- Les états passent par les attributs ARIA ou `data-*`, pas par des classes : `[aria-pressed='true']`, `[aria-current='page']`, `[aria-busy='true']`, `[data-kind='danger']`, `[data-tone='mint']`.
- Les champs natifs (`input`, `select`, `textarea`, cases, interrupteurs) sont stylés globalement : **aucune classe** sur eux.
- Un ensemble de pièces répétées dans une zone (l'administration) se partage par un **kit de mixins** qui écrit les règles des classes locales (`admin/_admin-kit.scss` : `kit.buttons`, `kit.table`, `kit.filters`…) ; chaque composant n'inclut que ce qu'il utilise.
- Une variante qui ne change que la couleur inclut seulement les couleurs (`ds.button-variant`, `ds.alert-colors`) pour ne pas recopier le style de base.
- `npm run lint:templates` refuse tout élément de plus de deux classes. Seule classe globale : `.visually-hidden`.
- Pas de `::ng-deep`, pas de `!important`. Budget par composant : 10 kB (avertissement), 16 kB (erreur) ; au-delà, découper le composant.

### Composants partagés

Les blocs composés sont des composants de `shared/ui` : `app-page-header`, `app-icon-tile`, `app-progress-ring`, `app-stat-card`, `app-state-chip`, `app-status-badge`, `app-avatar`, `app-mascot`, `app-empty-state`, `app-error-state`, `app-skeleton`, `app-listen-buttons`, `app-paginator`, `app-question` (une question de test, de mini-quiz ou d'exercice : choix, réponse tapée ou mots à ordonner, puis correction) et `app-lesson-check` (exercices de vérification d'un mini-cours, corrigés aussitôt). Les cartes de révision (`app-recognize-card`, `app-produce-card`, qui sert aussi la carte « écouter », et `app-rating-buttons`) sont dans `shared/ui/review-card`, partagées par la session du jour et la page « Réviser ». `app-stat-card` prend une variation (`delta`) et son ton (`deltaTone`, neutre pour une baisse qui n'est pas une mauvaise nouvelle). La **vitrine `/design`** (servie seulement en développement, `npm start`) les montre avec les contrôles dans tous leurs états, en clair et en sombre : tout nouveau composant partagé y est ajouté.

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
- [ ] Clair **et** sombre vérifiés.
- [ ] `npm run lint:styles`, `npm run lint:templates` et `npm run test:styles` passent.
- [ ] Serveur de développement lancé et URL communiquée pour essai.
