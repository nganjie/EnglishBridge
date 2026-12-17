# Design — Consultation et audio

Date : 2026-12-17
Statut : Implémentée
Branche : `feature/consultation-audio`
Plan : `docs/plans/2026-12-17-consultation-audio.md` (après validation)

## Objectif

L'apprenant parcourt le contenu validé : domaines, thèmes, puis le contenu d'un thème, niveau par niveau. Chaque mot, expression et phrase d'exemple **s'écoute**, à vitesse normale ou ralentie, avec sa phonétique. Les mini-cours se lisent et leurs exemples s'écoutent aussi. C'est le premier écran apprenant ; il prépare la révision (fonctionnalité suivante), qui réutilisera le même lecteur audio.

Cahier des charges : « Chaque élément a son audio, sans exception » (§ éléments), critère « L'audio de chaque mot, expression et phrase d'exemple, avec lecture ralentie ». Dossier technique : § « Audio, images et reconnaissance vocale ».

## Problème / état actuel

- **API apprenant déjà en place** (fonctionnalité `contenu`) : `GET /api/domains` (catalogue avec le nombre d'éléments validés par niveau), `GET /api/themes/{id}/items?level=`, `GET /api/themes/{id}/lessons?level=`. Elles ne renvoient que le contenu validé et les thèmes actifs.
- **Données audio déjà prévues** sur `Item` : `Phonetic`, `HumanAudioUrl`, `PronunciationCheckNeeded`. Rien ne les remplit aujourd'hui en dehors de l'édition manuelle, et l'IA ne peut pas fournir `HumanAudioUrl`.
- **Frontend apprenant** : seule la page d'accueil provisoire (`features/home`, état de l'API) existe. Aucun lecteur audio.
- **Administration** : la file « À valider » et la liste des éléments ne permettent pas d'écouter, alors que le cahier des charges le demande pour la validation.

## Décisions (validées avec le propriétaire le 2026-12-17)

| # | Question | Décision |
| --- | --- | --- |
| A1 | Source de l'audio | **Synthèse vocale du navigateur** (Web Speech API, `speechSynthesis`) pour tout, comme le prévoit le dossier technique. Si l'élément a un `HumanAudioUrl`, ce fichier est joué à la place pour la vitesse normale. Aucun fichier audio n'est généré ni stocké par le serveur. |
| A2 | Enregistrements humains | Pas de recherche automatique sur Wikimedia Commons dans cette fonctionnalité (elle demande un accès réseau sortant et un traitement des licences). L'IA et l'administrateur peuvent renseigner `human_audio_url`, **limité aux fichiers de `upload.wikimedia.org`** (sinon refus `validation.invalid`, champ `human_audio_url` en `invalid`). La recherche automatique est reportée à la V2 (« l'oral et l'image »). |
| A3 | Lecture ralentie | Synthèse à **0,7×** pour le bouton « ralenti » (y compris quand un enregistrement humain existe : le ralenti utilise alors la synthèse, plus naturelle qu'un fichier étiré). |
| A4 | Accent | **Britannique par défaut**, bascule britannique / américain dans l'en-tête apprenant, mémorisée dans le navigateur (`localStorage`). Elle migrera vers les paramètres du compte avec la fonctionnalité `tableau-de-bord` ou `mise-en-ligne`. La voix choisie est la meilleure voix `en-GB` (ou `en-US`) disponible sur l'appareil. |
| A5 | Aucune voix anglaise sur l'appareil | Les boutons d'écoute restent visibles mais désactivés, avec une infobulle « Aucune voix anglaise sur cet appareil ». Jamais d'erreur bloquante. |
| A6 | Parcours apprenant | **Accueil = catalogue** (domaines puis thèmes, avec le nombre d'éléments par niveau ; un thème sans contenu validé est grisé). **Page thème** : contrôle segmenté des niveaux présents (A1… C2), onglets « Éléments » et « Mini-cours ». L'état de l'API sort de l'accueil (il ne reste que dans un message d'erreur si elle est injoignable). |
| A7 | Présentation d'un élément | Liste, une ligne par élément : anglais (en avant), phonétique, français, boutons écouter / ralenti, exemples dépliables avec leur propre bouton d'écoute. Pas de mode « carte » ici : il viendra avec la révision. |
| A8 | Écoute côté administration | Ajout des boutons écouter / ralenti dans la file « À valider », la liste des éléments et l'aperçu de mini-cours, avec le même service audio. Le drapeau « prononciation à vérifier » est affiché en administration uniquement (icône d'alerte). |

## Périmètre

### A. Données (entités, migration)

Aucune nouvelle table ni colonne. Validation de `HumanAudioUrl` (A2) dans le service des éléments.

### B. Services (règles métier)

- `ItemService` : `HumanAudioUrl` facultatif, mais s'il est fourni, URL absolue `https://upload.wikimedia.org/…` et extension audio (`.ogg`, `.oga`, `.mp3`, `.wav`, `.flac`) ; sinon champ `human_audio_url` en `invalid` dans `validation.invalid`, comme toute validation de champ.
- Requêtes de création et de modification (`SaveItemRequest`, `NewItemRequest` de l'IA, `ImportItem` de l'import) : ajout de `HumanAudioUrl` et `PronunciationCheckNeeded`, facultatifs (absents = aucun lien, drapeau baissé).

### C. Contrôleurs (endpoints, rôles)

Pas de nouvel endpoint. Les endpoints existants (apprenant, administration, IA) acceptent et renvoient les deux champs.

### D. Frontend (écrans, composants)

- **`core/audio/speech-service.ts`** (racine) : liste des voix (chargement asynchrone `voiceschanged`), choix de la voix selon l'accent, `speak(text, { rate })`, `play(url)` pour un enregistrement, `stop()`, signal `speaking` (texte en cours) et `available`. Une seule lecture à la fois : une nouvelle lecture coupe la précédente.
- **`core/audio/accent-service.ts`** : signal `accent` (`en-GB` | `en-US`), persistance `localStorage`.
- **`shared/ui/listen-buttons`** (dans `SharedModule`) : deux boutons icône (`Volume2` « Écouter », `Snail` « Écouter lentement »), `aria-label` et infobulle, état « en cours de lecture » visible, désactivés si `available` est faux. Entrées : `text`, `humanAudioUrl?`.
- **`features/catalog`** (module chargé à la demande, route `''`) : catalogue des domaines et thèmes.
- **`features/theme`** (route `themes/:id`) : niveaux, onglets Éléments / Mini-cours, liste des éléments (A7), lecture d'un mini-cours (résumés, explication bilingue, exemples écoutables, pièges).
- **En-tête apprenant** : nom de l'application, bascule d'accent (contrôle segmenté « UK / US »), lien Administration.
- **Administration** : `app-listen-buttons` dans la file « À valider », la liste des éléments, l'aperçu des mini-cours ; champs `human_audio_url` et « prononciation à vérifier » dans le formulaire d'élément (s'ils n'y sont pas déjà).

### E. MCP

- `add_items` et `update_item` acceptent `human_audio_url` et `pronunciation_check_needed`. Description de l'outil : ne fournir qu'un lien direct `upload.wikimedia.org` vérifié, et marquer les mots piégeux (*read*, *live*, *lead*, sigles).

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Navigateur sans `speechSynthesis` ou sans voix anglaise | Boutons désactivés avec infobulle (A5) |
| Voix chargées après le premier rendu (Chrome) | Le service se met à jour sur `voiceschanged` ; les boutons s'activent sans recharger |
| Enregistrement humain introuvable ou illisible | Bascule silencieuse sur la synthèse vocale |
| Clic sur un autre bouton pendant une lecture | La lecture en cours s'arrête, la nouvelle démarre |
| Clic sur le bouton de la lecture en cours | Arrêt |
| Thème inactif, inexistant, ou sans contenu validé au niveau choisi | Page thème : message « Aucun contenu à ce niveau » ; thème inexistant : retour au catalogue avec message |
| API injoignable | Message d'erreur avec « Réessayer », sur le catalogue comme sur la page thème |
| `human_audio_url` hors Wikimedia ou sans extension audio | 400 `validation.invalid`, `human_audio_url: invalid` (API, MCP, import, administration) |

## Tests attendus

- Services (unitaires) : validation de `HumanAudioUrl` (acceptée, autre domaine, `http`, extension absente, vide).
- API / intégration : création et modification d'un élément avec `human_audio_url` par l'IA et par l'administration ; refus d'une URL invalide.
- MCP : `add_items` avec `human_audio_url` invalide → résultat `invalid` avec le code.
- Frontend : `SpeechService` avec un faux `speechSynthesis` (choix de voix par accent, vitesse, arrêt de la lecture précédente, indisponible) ; `AccentService` (persistance) ; `ListenButtons` (états) ; catalogue (thème grisé, navigation) ; page thème (niveaux, onglets, vide, erreur). Captures 360 et 1280 px.

## Non-objectifs

- Recherche automatique d'enregistrements humains et d'images (V2).
- Images des éléments (V2, « l'oral et l'image »).
- Reconnaissance vocale, prononciation, shadowing, dictée (V2).
- Synthèse neuronale dans le navigateur (Kokoro), sauf si la qualité de la Web Speech API déçoit.
- Progression, cartes de révision, mémorisation de ce qui a été consulté (fonctionnalité `revision-fsrs`).
- Recherche plein texte côté apprenant.

## Risques et limites connues

- **Qualité et disponibilité des voix** très variables selon le système (excellentes sur macOS / iOS / Android récents, parfois robotiques ou absentes sous Linux). Le service choisit la meilleure voix disponible, mais ne peut pas en fournir une.
- **iOS / Safari** n'autorise la synthèse qu'après une action de l'utilisateur : la lecture n'est jamais automatique dans cette fonctionnalité.
- Les tests ne peuvent pas vérifier la qualité réelle de la prononciation : vérification manuelle sur au moins un navigateur (Chrome) pendant l'implémentation.
