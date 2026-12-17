# Consultation et audio — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** l'apprenant parcourt le contenu validé et écoute chaque mot, expression et exemple, à vitesse normale ou ralentie.

**Architecture :** côté API, deux champs audio de plus dans les requêtes d'élément, avec validation du lien Wikimedia. Côté frontend, `SpeechService` et `AccentService` dans `core/audio/`, le composant `app-listen-buttons` dans `SharedModule`, deux modules apprenant (`CatalogModule`, `ThemeModule`) qui remplacent `HomeModule`, et l'écoute dans les écrans d'administration.

**Spec :** `docs/specs/2026-12-17-consultation-audio-design.md`

**Branche :** `feature/consultation-audio` (depuis `develop`)

**Stack concernée :** .NET 10 / xUnit / SDK MCP C# / Angular 22 (NgModule, signals) / Vitest.

## Écarts par rapport à la spec (décidés à la planification)

1. Les deux nouveaux champs sont ajoutés **en fin** des records `SaveItemRequest`, `NewItemRequest` et `ImportItem`, avec une valeur par défaut, pour ne pas changer les appels existants.
2. Le formulaire d'élément (tâche 7, étape 2) est fait dès la tâche 3 : le type `SaveItemRequest` exige les deux champs, la compilation l'impose.
3. `SpeechService` reçoit le navigateur par un seul jeton `SPEECH_PLATFORM` (synthèse, création d'énoncé, création d'`Audio`) au lieu de deux ; faux partagé dans `core/audio/speech-testing.ts`.
4. Le catalogue apprenant renvoie aussi le nombre de **mini-cours** validés par niveau (`lesson_counts`) : sans lui, un thème qui n'a que des mini-cours paraîtrait vide.
5. La page d'un thème charge tout son contenu validé en une fois et filtre par niveau dans le navigateur ; un thème introuvable affiche un message avec le lien « Catalogue », sans redirection.
6. Les mini-cours réutilisent `app-lesson-preview` (déjà « tel que l'apprenant le voit »), complété par l'écoute du résumé, des exemples et des pièges : l'aperçu de l'administration en profite aussi.
8. La file de validation renvoie aussi `human_audio_url` et `pronunciation_check_needed` (`ReviewEntryDto`), pour écouter un élément avant de le valider.
7. Sur téléphone, le lien « Administration » de l'en-tête devient une icône avec infobulle, pour laisser la place à la bascule UK / US.

## Contraintes globales

- Erreur de champ : `validation.invalid` avec `details.human_audio_url = "invalid"` (BACKEND.md).
- Une modification remplace tous les champs : le formulaire d'élément envoie toujours `human_audio_url` et `pronunciation_check_needed`.
- Frontend : NgModule, OnPush, signals ; icônes Lucide avec `aria-label` et infobulle ; aucun texte d'aide à l'interface (FRONTEND.md, partie 2).
- `speechSynthesis` n'est jamais appelé directement par un composant : toujours par `SpeechService`, que les tests remplacent par un faux.

---

### Tâche 1 : champs audio dans l'API

**Fichiers :**
- Modifier : `Models/Content/ItemModels.cs`, `Models/Ai/AiModels.cs`, `Models/Content/ImportModels.cs`, `Api/Services/ItemService.cs`, `Api/Services/AiContentService.cs`, `Api/Services/ContentImportService.cs`, `Api/Services/RequestValidation.cs`
- Tests : `Tests/Services/ItemServiceTests.cs`, `Tests/Controllers/AiControllerTests.cs`, `Tests/Services/ContentImportServiceTests.cs`

**Interfaces :**
- Produit : `SaveItemRequest(…, uint? Version = null, string? HumanAudioUrl = null, bool PronunciationCheckNeeded = false)` ; idem en fin de `NewItemRequest` et `ImportItem`. `RequestValidation.WikimediaAudio(field, value)`.

- [x] **Étape 1 : tests qui échouent** — création avec lien Wikimedia valide (enregistré, renvoyé) et drapeau ; liens refusés : `http://`, autre domaine, sans extension audio, trop long ; ajout IA par lot avec lien invalide → `invalid` + `human_audio_url` ; import avec lien → conservé.
- [x] **Étape 2 : lancer — ÉCHEC attendu**
- [x] **Étape 3 : implémenter** — champs, validation, `Apply`, transmission dans l'IA et l'import.
- [x] **Étape 4 : lancer — SUCCÈS** ; suite complète.
- [x] **Étape 5 :** commit `feat(consultation-audio): lien d'enregistrement humain et drapeau de prononciation`.

### Tâche 2 : outils MCP

**Fichiers :**
- Modifier : `Mcp/Tools/ItemTools.cs`
- Tests : `Tests/Mcp/McpServerTests.cs`

- [x] **Étape 1 :** test : `update_item` expose `human_audio_url` et `pronunciation_check_needed` (facultatifs) ; `add_items` avec un lien hors Wikimedia → ligne `invalid`.
- [x] **Étape 2 :** paramètres de `update_item` (facultatifs, en fin) ; descriptions : lien direct `upload.wikimedia.org` vérifié seulement, drapeau pour les mots piégeux.
- [x] **Étape 3 :** tests verts ; commit `feat(consultation-audio): audio dans les outils MCP`.

### Tâche 3 : services audio du frontend

**Fichiers :**
- Créer : `core/audio/accent-service.ts` (+ spec), `core/audio/speech-service.ts` (+ spec)
- Modifier : `core/api/content-models.ts` (champs de `SaveItemRequest`)

**Interfaces :**
- `AccentService` : `accent: Signal<'en-GB' | 'en-US'>`, `set(accent)` ; clé `localStorage` `eb.accent`.
- `SpeechService` : `available: Signal<boolean>`, `playing: Signal<string | null>` (clé de la lecture en cours), `play(key, text, { slow, humanAudioUrl })`, `stop()`. Jeton d'injection `SPEECH_SYNTHESIS` (par défaut `window.speechSynthesis`, ou `null`) et fabrique `AUDIO_FACTORY` pour les tests.

- [x] **Étape 1 : tests qui échouent** — accent par défaut et persistance ; choix de la voix (`en-GB` exacte, sinon toute voix `en-*`, sinon indisponible) ; voix chargées après coup (`voiceschanged`) ; vitesse 1 et 0,7 ; lecture humaine en normal, synthèse en ralenti ; échec de l'enregistrement → synthèse ; nouvelle lecture coupe la précédente ; même clé → arrêt ; `playing` revient à `null` à la fin.
- [x] **Étape 2 : implémenter.**
- [x] **Étape 3 :** tests verts ; commit `feat(consultation-audio): services de lecture et d'accent`.

### Tâche 4 : boutons d'écoute partagés

**Fichiers :**
- Créer : `shared/ui/listen-buttons/listen-buttons.ts|html|scss|spec.ts`
- Modifier : `shared/shared-module.ts` (déclaration, icônes `Volume2`, `Snail`, `Square`)

- [x] **Étape 1 :** composant : entrées `text`, `humanAudioUrl`, `label` (texte lu pour l'`aria-label`) ; deux `icon-button` de taille fixe ; l'icône devient « arrêter » pendant sa propre lecture ; désactivés + infobulle « Aucune voix anglaise sur cet appareil » si indisponible.
- [x] **Étape 2 :** tests (appel du service normal / ralenti, état en lecture, désactivé).
- [x] **Étape 3 :** commit `feat(consultation-audio): boutons d'écoute`.

### Tâche 5 : en-tête apprenant et catalogue

**Fichiers :**
- Créer : `features/catalog/` (module, routing, `catalog-page`), `core/api/learner-api.ts` (+ spec), `shared/ui/accent-switch/` (contrôle segmenté UK / US)
- Modifier : `app-routing-module.ts`, `app.html` / en-tête (bascule d'accent, lien Administration)
- Supprimer : `features/home/` (l'état de l'API n'apparaît plus que dans le message d'erreur)

- [x] **Étape 1 :** `LearnerApi` : `catalog()`, `themeItems(id, level?)`, `themeLessons(id, level?)` ; tests HTTP.
- [x] **Étape 2 :** catalogue : domaines en sections pleine largeur, thèmes en liste ; niveaux disponibles et nombre d'éléments par thème ; thème sans contenu grisé et non cliquable ; chargement, vide, erreur + « Réessayer ».
- [x] **Étape 3 :** tests (rendu, thème grisé, erreur) ; captures 360 / 1280 px ; commit `feat(consultation-audio): catalogue apprenant`.

### Tâche 6 : page d'un thème

**Fichiers :**
- Créer : `features/theme/` (module, routing `themes/:id`, `theme-page`, `item-row`, `lesson-view`)

- [x] **Étape 1 :** niveaux présents en contrôle segmenté (premier niveau par défaut, mémorisé dans l'URL `?level=`) ; onglets Éléments / Mini-cours (compte dans l'onglet) ; ligne d'élément (A7) avec exemples dépliables ; mini-cours : résumés, explication, exemples écoutables, pièges.
- [x] **Étape 2 :** thème introuvable → retour au catalogue avec message ; niveau vide ; erreur.
- [x] **Étape 3 :** tests (niveaux, onglets, dépliage, introuvable) ; captures 360 / 1280 px ; commit `feat(consultation-audio): page d'un thème`.

### Tâche 7 : écoute en administration

**Fichiers :**
- Modifier : `admin/review/review-page.html`, `admin/items/…` (liste et formulaire), aperçu de `lesson-form`

- [x] **Étape 1 :** `app-listen-buttons` dans la file « À valider » (éléments), la liste des éléments et l'aperçu des mini-cours (exemples) ; icône d'alerte « Prononciation à vérifier » quand le drapeau est levé.
- [x] **Étape 2 :** formulaire d'élément : champ « Enregistrement (Wikimedia) » avec bouton d'écoute, case « Prononciation à vérifier » ; erreur `invalid` affichée sous le champ.
- [x] **Étape 3 :** tests ; captures ; commit `feat(consultation-audio): écoute dans l'administration`.

### Tâche 8 : vérification finale et documentation

- [x] Suite backend complète ; `ng build` ; tests frontend.
- [x] Vérification manuelle dans Chromium (sans tête, donc sans voix réelles : deux voix simulées) : voix choisie selon l'accent, lecture normale et ralentie, bascule d'accent (au moins le déclenchement de `speechSynthesis.speak` avec la bonne voix et la bonne vitesse).
- [x] Docs : `FRONTEND.md` (audio : `SpeechService`, `app-listen-buttons`), `GLOSSARY.md` (accent, enregistrement humain), feuille de route ; spec `Implémentée` ; PR vers `develop`, fusion.
