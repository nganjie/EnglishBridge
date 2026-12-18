# Design — Tableau de bord de progression

Date : 2026-12-18
Statut : Implémentée (T1 à T12 validées le 2026-12-18)
Dépend de : `revision-fsrs` (cartes, journal des réponses, états des éléments), `quiz-tests` (passages de tests, thèmes validés)
Branche : `feature/tableau-de-bord`
Plan : [`docs/plans/2026-12-18-tableau-de-bord.md`](../plans/2026-12-18-tableau-de-bord.md)

## Objectif

L'apprenant voit en un coup d'œil où il en est et sur quoi travailler :

- son **niveau actuel** et la part du niveau suivant déjà couverte ;
- l'**avancement** de chaque domaine et de chaque thème ;
- le nombre de **mots et d'expressions acquis et maîtrisés** ;
- ses **jours d'étude consécutifs** et le **temps passé** ;
- ses **erreurs les plus fréquentes** et ses **points faibles** ;
- l'**historique de ses tests** et de ses notes ;
- un **bilan de la semaine**.

Cahier des charges : « Suivi de la progression » (tableau de bord, bilan hebdomadaire), critère d'acceptation « Un tableau de bord de progression simple ». Maquette validée : écran « Progression » (`WebProgression`), éléments de l'accueil (`DarkAccueil`).

## Problème / état actuel

- Les données existent déjà mais ne sont montrées nulle part dans leur ensemble :
  - le journal des réponses (`review_logs` : date, note, durée, origine) ;
  - l'état de chaque élément (`MasteryState`, déduit des cartes) ;
  - les passages de tests (`test_results`) et le thème validé (`TestService`).
- La seule vue de progression est par thème : pastilles d'état des mots et état du test sur la page d'un thème.
- Le menu n'a pas d'entrée « Progression » ; l'accueil (parcours) n'affiche ni série de jours ni mots acquis.

## Décisions (validées)

| # | Question | Proposition |
| --- | --- | --- |
| T1 | Où l'afficher | Une **nouvelle page « Progression »** (`/progression`), entrée du menu entre « Session » et « Profil », comme dans la maquette. L'accueil garde le parcours ; son bandeau « Session du jour » gagne la **série de jours** et le nombre de **mots acquis**. |
| T2 | Période des chiffres | Les **30 derniers jours** (jusqu'à aujourd'hui inclus), comparés aux **30 jours précédents** (« +18 % », « +4 pts », « +35 min »). Les jours se comptent dans le fuseau du navigateur (`?tz=`), comme la session. Pas de sélecteur de période en V1. |
| T3 | Chiffres clés | Quatre cartes : **cartes révisées** (réponses de session), **taux de réussite** (réponses autres que « À revoir »), **nouveaux mots** (éléments vus pour la première fois), **temps d'étude** (T5). |
| T4 | Série de jours | Un jour compte s'il a **au moins une réponse** (session, mini-quiz ou test). La série en cours va jusqu'à aujourd'hui, ou jusqu'à hier si aujourd'hui n'est pas encore fait : elle ne tombe à 0 que le lendemain d'un jour manqué. Le **record** est calculé sur tout l'historique. Calendrier de régularité sur les **12 dernières semaines** (intensité selon le nombre de réponses). |
| T5 | Temps d'étude | Somme des durées de réponse aux cartes, **plafonnées à 60 s chacune** (une carte laissée ouverte ne compte pas une heure), plus la durée des tests et mini-quiz terminés, **plafonnée à 30 min** par passage. La lecture des mini-cours et des pages n'est pas mesurée en V1. |
| T6 | Mes mots | Répartition des éléments validés du catalogue : **maîtrisés**, **acquis**, **en apprentissage**, **à revoir** (au moins une carte due maintenant) et **nouveaux** (jamais vus). Même calcul que la page d'un thème (`MasteryState`). |
| T7 | Niveau actuel | Le plus haut niveau CECRL dont **au moins 80 % des éléments validés sont acquis ou maîtrisés**, ainsi que tous les niveaux en dessous. Il ne descend jamais sous le **niveau de départ** choisi à l'inscription. Pour chaque niveau : part des éléments acquis, et l'état « Acquis », « En cours » ou « À venir » (barres de la maquette). Un niveau sans contenu validé est « À venir » et ne bloque pas les suivants. |
| T8 | Avancement des domaines et thèmes | Par domaine puis par thème : part des éléments **acquis ou maîtrisés** sur les éléments validés, nombre de **thèmes validés** (test réussi et 80 % acquis, par niveau). Les thèmes sont dépliables sous leur domaine ; un clic ouvre la page du thème au bon niveau. |
| T9 | Points faibles | Les **10 éléments les plus ratés** sur les 30 derniers jours : nombre de réponses « À revoir » (session et tests), puis nombre d'oublis de la carte (`lapses`). On affiche l'anglais, le français, le thème, le nombre d'erreurs et l'état de l'élément, avec un lien vers le thème. Les erreurs d'écrit et d'oral (`error_log`) viendront avec la pratique (V2). |
| T10 | Historique des tests | Les **tests de fin de thème** terminés, du plus récent au plus ancien : date, thème et niveau, note, réussi ou non, lien vers le résultat (`/tests/:id`). Pagination par 20. Les mini-quiz ne sont pas listés un par un : leur **taux de réussite moyen** sur 30 jours est un chiffre du bilan. |
| T11 | Bilan de la semaine | En tête de page, les **7 derniers jours** : réponses, nouveaux mots, éléments devenus acquis, temps d'étude, jours étudiés sur 7, et « À travailler » (les 3 premiers points faibles). Il est calculé à l'ouverture de la page : rien n'est envoyé (ni e-mail ni notification) en V1. |
| T12 | Accès de l'IA (`get_progress`, `get_weak_items`) | **Reporté.** Le jeton de l'IA n'est lié à aucun apprenant, et la plateforme est ouverte à plusieurs comptes. Laisser l'IA lire la progression d'un apprenant demandera un jeton par apprenant et son accord : ce sera une fonctionnalité à part. |

## Périmètre

### A. Données

- **Aucune nouvelle table** : tout est calculé à la demande à partir de `review_logs`, `review_cards`, `test_results`, `items`, `themes` et `domains`.
- Nouvel index `review_logs (card_id, reviewed_at)` déjà présent ; ajout de `review_cards (user_id, item_id)` si le plan montre qu'il manque, et de `test_results (user_id, completed_at)` pour l'historique.

### B. Services

- `IDashboardService` / `DashboardService` : chiffres clés et comparaison (T2, T3), série et calendrier (T4), temps d'étude (T5), répartition des mots (T6), niveaux (T7), domaines et thèmes (T8), points faibles (T9), bilan de la semaine (T11).
- Calculs purs (série de jours, niveau actuel, plafonds de durée) dans une classe statique testée seule, comme `StudyDay`.
- `ITestService` : historique paginé des passages de l'apprenant (T10).
- Le calcul d'état d'un élément (`CardReviews.StateOf`) et du thème validé est réutilisé, pas recopié.

### C. Contrôleurs

| Méthode | Route | Rôle | Réponse |
| --- | --- | --- | --- |
| GET | `/api/progress/dashboard?tz=` | apprenant | Bilan de la semaine, chiffres clés et comparaison, cartes par jour (30 jours), calendrier (12 semaines), série et record, mes mots, niveaux, niveau actuel |
| GET | `/api/progress/domains` | apprenant | Avancement par domaine et par thème (T8) |
| GET | `/api/progress/weak-items` | apprenant | Les 10 points faibles (T9) |
| GET | `/api/tests?kind=theme_end&offset=&limit=` | apprenant | Historique des tests (T10) |

Chaque route ne lit que les données de l'apprenant connecté ; l'IA n'y a pas accès (403).

### D. Frontend

- **Module `ProgressModule`** (`/progression`), page en sections pleine largeur (pas de cartes dans des cartes) :
  1. **En-tête** : titre, période, série en cours (pastille flamme).
  2. **Cette semaine** (T11).
  3. **Chiffres clés** : quatre `app-stat-card` avec leur évolution.
  4. **Cartes révisées par jour** : histogramme sur 30 jours, en SVG fait maison (pas de bibliothèque de graphiques), avec infobulle et un tableau équivalent pour les lecteurs d'écran.
  5. **Mes mots** (T6), **Régularité** (calendrier, record) et **Niveaux** (T7).
  6. **Domaines et thèmes** (T8), **Points faibles** (T9) et **Historique des tests** (T10).
- **Menu** : entrée « Progression » (icône graphique), sur ordinateur et sur mobile.
- **Accueil** : la série et les mots acquis dans le bandeau « Session du jour ».
- États vide (nouvel inscrit : la mascotte invite à commencer une session), chargement (squelettes) et erreur, comme les autres pages.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Nouvel inscrit, aucune réponse | Page lisible : zéros, série 0, niveau = niveau de départ, invitation à faire sa première session |
| Période précédente vide | L'évolution n'est pas affichée (pas de « +∞ % ») |
| Fuseau absent ou inconnu | UTC, comme la session |
| Élément rejeté ou supprimé après avoir été appris | Il sort des totaux du catalogue ; ses réponses passées restent dans les chiffres de la période |
| Changement de fuseau (voyage) | Les jours sont recalculés dans le nouveau fuseau : la série peut gagner ou perdre un jour en bordure, c'est accepté |
| Mini-quiz passé sans réponse | Ne compte ni comme test ni comme jour d'étude |

## Tests attendus

- **Calculs purs** : série (aujourd'hui fait ou non, trou d'un jour, record), plafonds de durée, niveau actuel (seuil 80 %, niveau de départ, niveau sans contenu).
- **DashboardService** sur PostgreSQL :
  - chiffres de la période et de la précédente ;
  - réponses de test exclues des « cartes révisées » mais comptées dans la série ;
  - répartition des mots ;
  - points faibles triés ;
  - données d'un autre apprenant jamais comptées.
- **API** : 401 sans compte, 403 pour l'IA, historique paginé.
- **Frontend** :
  - page avec données, page vide, erreur ;
  - histogramme et son tableau accessible ;
  - dépliage d'un domaine et lien vers un thème ;
  - entrée de menu ;
  - captures à 360 et 1280 px, clair et sombre.

## Non-objectifs

- Accès de l'IA à la progression (T12).
- Bilan envoyé par e-mail ou notification, rappels quotidiens et défis hebdomadaires (cahier des charges, « Rappels et défis »).
- Export de la progression (avec la mise en ligne ou plus tard).
- Vue de la progression des apprenants par l'administrateur.
- Erreurs d'écrit et d'oral (V2, avec la pratique).
- Sélecteur de période, objectifs du jour.

## Risques et limites connues

- **Performance** : tout est calculé à chaque ouverture. Avec un apprenant, quelques milliers de réponses par an suffisent largement ; si la page devient lente (plus de 300 ms côté API), une table de résumés par jour pourra être ajoutée sans changer l'API.
- **Temps d'étude approximatif** : les plafonds évitent les heures fantômes, mais une réflexion longue et honnête sur une carte est tronquée à 60 s.
- **Niveau actuel** : il dépend du contenu validé disponible. Tant que l'IA n'a pas rempli un niveau, 80 % de peu d'éléments peut suffire à l'atteindre ; la page affiche le nombre d'éléments du niveau pour que ce soit lisible.
