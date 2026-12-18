# Design — Révision espacée (FSRS)

Date : 2026-12-17
Statut : Implémentée (R1 à R10 validées le 2026-12-17 ; écarts notés dans le plan)
Dépend de : `comptes` (la progression appartient à l'apprenant connecté)
Branche : `feature/revision-fsrs`
Plan : `docs/plans/2026-12-17-revision-fsrs.md`

## Objectif

Chaque jour, l'apprenant ouvre **sa session** : d'abord les révisions arrivées à échéance, puis une dizaine d'éléments nouveaux du thème en cours. Chaque élément est révisé sous deux angles, **reconnaître** (anglais → sens) et **produire** (français → anglais). Après chaque réponse, l'algorithme FSRS calcule la prochaine échéance : un élément raté revient vite, un élément su s'espace de plus en plus.

Cahier des charges : « Parcours d'apprentissage quotidien » (étapes 1 et 2), « Révision », « Suivi de la progression » (états). Dossier technique : « Moteur de répétition espacée ».

## Problème / état actuel

- Le contenu validé est consultable (`consultation-audio`), mais rien n'enregistre ce que l'apprenant a appris : aucune table de progression.
- La plateforme est ouverte à plusieurs apprenants : la fonctionnalité `comptes`, livrée avant celle-ci, apporte l'inscription, la connexion et les rôles Apprenant / Admin. Toute progression est rattachée à **l'apprenant connecté** (`user_id`), et chaque requête ne voit que ses propres cartes.
- Le lecteur audio (`app-listen-buttons`) est prêt à être réutilisé dans les cartes.

## Décisions (validées)

| # | Question | Proposition |
| --- | --- | --- |
| R1 | Implémentation de FSRS | **Écrite dans le projet** : service pur `FsrsScheduler` (sans base), portage fidèle du planificateur **officiel py-fsrs 6.3.4** (FSRS-6, 21 paramètres par défaut, rétention visée 0,9, étapes d'apprentissage 1 min et 10 min, réapprentissage 10 min, intervalle maximal 36 500 jours, valeurs par défaut de py-fsrs). Seule différence : l'aléa d'espacement (« fuzz ») est désactivé, pour des échéances reproductibles et testables. Les tests comparent ses résultats à des **valeurs de référence produites par py-fsrs** lui-même (séquences de notes figées dans le dépôt). Le portage C# existant sur NuGet (`FsrsSharp`) suit l'ancienne version 5 et n'a qu'un auteur : je préfère ne pas en dépendre. L'optimiseur de paramètres est hors périmètre. |
| R2 | Compétences en V1 | **Reconnaître** et **produire** uniquement, comme prévu dans la feuille de route. **Écouter** et **prononcer** viendront avec la V2 (reconnaissance vocale). Le modèle de données prévoit les quatre. |
| R3 | Quand une carte naît | À la **première présentation** de l'élément dans une session (étape « nouveau contenu ») : deux cartes, une par compétence, créées ensemble. Rien n'est créé en avance pour tout le contenu. |
| R4 | Choix du nouveau contenu | Le **thème en cours** est le premier thème (ordre des domaines, puis des thèmes) qui a encore des éléments validés jamais vus **au niveau le plus bas** où il en reste ; on épuise A1 partout avant A2 (cahier des charges : « les mêmes thèmes au niveau supérieur »). L'apprenant peut aussi **choisir un thème et un niveau** depuis la page du thème (« Apprendre ce niveau ») : ce choix devient le thème en cours jusqu'à épuisement. |
| R5 | Quotas par jour | **10 nouveaux éléments** et **100 révisions** au plus par jour, en constantes de configuration (`Learning:NewItemsPerDay`, `Learning:MaxReviewsPerDay`). L'écran Paramètres de l'administration viendra plus tard. Une journée manquée ne crée pas de rattrapage au-delà du plafond. |
| R6 | Début de la journée | Le navigateur envoie son **fuseau horaire IANA** (`Intl.DateTimeFormat().resolvedOptions().timeZone`) ; l'API compte « aujourd'hui » dans ce fuseau, avec UTC par défaut si le fuseau est absent ou inconnu. |
| R7 | Carte « reconnaître » | Le mot anglais (et son audio), puis **« Voir la réponse »** : sens, phonétique, un exemple. L'apprenant se note avec quatre boutons : **À revoir, Difficile, Bien, Facile**, chacun avec l'intervalle qu'il produira (« 10 min », « 3 j »…). |
| R8 | Carte « produire » | Le français ; l'apprenant **tape l'anglais**. Vérification tolérante : casse, ponctuation, espaces, apostrophes typographiques et formes contractées (*I'm* = *I am*). Réponse juste : boutons **Difficile, Bien, Facile** (Bien par défaut). Réponse fausse : la bonne réponse s'affiche, note **À revoir**, avec un bouton « J'avais bon » pour une faute de frappe, qui note alors Difficile. |
| R9 | Déroulé de la session | Révisions dues d'abord (les plus en retard en premier), puis les nouveaux éléments : chacun est **présenté** (anglais, audio, phonétique, sens, exemples), puis sa carte « reconnaître » est posée dans la foulée ; sa carte « produire » arrive plus loin dans la session. Une carte notée À revoir ou en étape d'apprentissage dont l'échéance tombe pendant la session **revient dans la même session**. La session s'arrête quand plus rien n'est dû ; on peut la quitter et la reprendre à tout moment. |
| R10 | États d'un élément | Déduits de la **stabilité FSRS** de ses cartes (la plus faible des deux) : **nouveau** (pas de carte), **en apprentissage** (< 7 jours), **acquis** (≥ 7 jours), **maîtrisé** (≥ 30 jours). Seuils en configuration (`Learning:AcquiredDays`, `Learning:MasteredDays`). Affichés en V1 sur la page d'un thème (pastille par élément) ; le tableau de bord les reprendra. |

## Périmètre

### A. Données (entités, migration)

- `review_cards` : `id`, `user_id`, `item_id` (FK, filtrée sur le contenu validé et non supprimé à la lecture), `skill` (`Recognize`, `Produce`, `Listen`, `Speak`), `state` (`Learning`, `Review`, `Relearning`), `step` (étape d'apprentissage, nullable), `stability`, `difficulty`, `due`, `last_review`, `reps`, `lapses`, `created_at`. Unicité (`user_id`, `item_id`, `skill`). Index (`user_id`, `due`).
- `review_logs` : `id`, `card_id`, `rating`, `reviewed_at`, `duration_ms`, `state_before`, `stability_after`, `difficulty_after`, `due_after`. Historique immuable (pas de suppression logique, pas d'audit dans `audit_log` : ce n'est pas du contenu).
- `learning_focus` : thème et niveau choisis par l'apprenant (R4), une ligne par utilisateur.

### B. Services

- `IFsrsScheduler` / `FsrsScheduler` (pur, `TimeProvider`) : `Review(card, rating, now)` → nouvel état + journal ; `PreviewIntervals(card, now)` → intervalle par note (R7).
- `IAnswerChecker` / `AnswerChecker` (pur) : comparaison tolérante (R8), testée sur une table de cas.
- `IStudySessionService` / `StudySessionService` : construit la file du jour (R4, R5, R6, R9), présente un élément (crée ses cartes), enregistre une réponse (FSRS + journal, contrôle que la carte appartient à l'utilisateur et est due), renvoie la carte suivante.
- `IProgressService` / `ProgressService` : état par élément d'un thème (R10).

### C. Contrôleurs

| Méthode | Route | Rôle | Corps / réponse |
| --- | --- | --- | --- |
| GET | `/api/study/session?tz=` | apprenant | Compteurs du jour (dues, nouveaux restants, faits) et **étape suivante** : une présentation d'élément, une carte à réviser (avec intervalles prévus), ou « terminé » |
| POST | `/api/study/items/{id}/seen` | apprenant | Marque la présentation vue, crée les deux cartes ; renvoie l'étape suivante |
| POST | `/api/study/cards/{id}/answer` | apprenant | `rating` (ou `answer` tapée pour « produire »), `duration_ms` ; renvoie la correction, le nouvel état et l'étape suivante |
| PUT | `/api/study/focus` | apprenant | `theme_id`, `level` (R4) ; `DELETE` pour revenir au parcours automatique |
| GET | `/api/themes/{id}/progress` | apprenant | État de chaque élément validé du thème (R10) |

Ces routes exigent un apprenant connecté ; chacun ne lit et ne note que ses propres cartes (404 sur la carte d'un autre). L'IA n'y a pas accès (403).

### D. Frontend

- **Module `StudyModule`** (route `/session`) : en-tête avec la progression de la session (barre et compteurs « à réviser / nouveaux »), une carte à la fois, centrée, une seule action principale. Raccourcis clavier : Entrée pour valider ou voir la réponse, 1 à 4 pour les notes (sans texte d'aide à l'écran ; libellés et infobulles suffisent).
- **Présentation d'un élément** : anglais en grand, `app-listen-buttons`, phonétique, sens, exemples écoutables, bouton « Continuer ».
- **Carte reconnaître / produire** (R7, R8), écoute toujours disponible ; pour « produire », l'audio n'est proposé qu'après la réponse.
- **Fin de session** : bilan court (cartes revues, nouveaux éléments, taux de réussite) et retour au catalogue.
- **Accueil (catalogue)** : bandeau « Session du jour » en tête, avec les compteurs et le bouton « Commencer » ou « Reprendre » ; « Rien à réviser aujourd'hui » quand tout est fait.
- **Page d'un thème** : bouton « Apprendre ce niveau » (R4) et pastille d'état par élément (R10).

### E. MCP

Aucun outil en V1 : la progression de l'apprenant ne concerne pas l'IA à ce stade.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Élément modifié après création de ses cartes | Les cartes restent ; la nouvelle version s'affiche |
| Élément supprimé, rejeté ou repassé « à vérifier » (modification par l'IA) | Ses cartes sont ignorées tant qu'il n'est pas de nouveau validé ; elles ne sont pas supprimées |
| Thème choisi épuisé à ce niveau | Retour automatique au parcours (R4), sans message bloquant |
| Plus aucun contenu nouveau | La session ne propose que les révisions |
| Réponse envoyée pour une carte non due ou déjà notée (double clic, deux onglets) | 409 `study.card_not_due`, l'écran recharge l'étape suivante |
| Fuseau horaire inconnu | UTC |
| Absence de plusieurs jours | Révisions plafonnées à 100 par jour, les plus en retard d'abord ; le reste glisse aux jours suivants |

## Tests attendus

- **FSRS** : séquences de notes sur plusieurs cartes, comparées aux valeurs de py-fsrs 6.3.4 (stabilité, difficulté, échéance, état) à 1e-6 près ; intervalles prévus par note.
- **Vérification des réponses** : table de cas (casse, ponctuation, apostrophes, contractions, articles, mauvaise réponse).
- **Session** : ordre (révisions puis nouveaux), quotas et fuseau horaire, choix du thème en cours et thème choisi, carte À revoir qui revient dans la session, carte non due refusée, contenu non validé ignoré.
- **API** : parcours complet sur PostgreSQL ; refus à l'IA (403) et sans connexion (401) ; carte d'un autre apprenant (404).
- **Frontend** : service de session, écrans de présentation, carte reconnaître, carte produire (juste, fausse, « J'avais bon »), fin de session, bandeau d'accueil ; captures 360 et 1280 px.

## Non-objectifs

- Cartes « écouter » et « prononcer », reconnaissance vocale (V2).
- Mise en pratique et mini-quiz de fin de session (fonctionnalité `quiz-tests`).
- Mini-cours présentés automatiquement à la première rencontre d'une notion (avec `quiz-tests`, qui apporte le mini-exercice de vérification).
- Révision à la demande d'un thème, d'un niveau ou des erreurs récentes (avec `tableau-de-bord`).
- Optimisation des paramètres FSRS sur l'historique de l'apprenant.
- Écran Paramètres (quotas, seuils) : configuration serveur en attendant.

## Risques et limites connues

- **Fidélité du portage FSRS** : maîtrisée par les valeurs de référence de py-fsrs ; une mise à jour de FSRS demandera de régénérer ces valeurs.
- **Vérification tolérante** : elle peut accepter une réponse fausse proche ou refuser une variante juste (synonyme) ; le bouton « J'avais bon » couvre le second cas. Les synonymes acceptés pourront être ajoutés au contenu plus tard.
- **Isolement des apprenants** : chaque requête filtre par `user_id` ; un test vérifie qu'un apprenant ne peut ni lire ni noter la carte d'un autre.
