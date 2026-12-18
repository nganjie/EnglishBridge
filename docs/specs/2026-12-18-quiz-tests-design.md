# Design — Exercices, mini-quiz et tests de fin de thème

Date : 2026-12-18
Statut : Implémentée (validée Q1 à Q12 le 2026-12-18)
Dépend de : `revision-fsrs` (cartes, états des éléments, session du jour)
Branche : `feature/quiz-tests`
Plan : `docs/plans/2026-12-18-quiz-tests.md`

## Objectif

L'apprenant vérifie ce qu'il sait vraiment, au-delà de l'auto-évaluation des cartes :

- **Mini-quiz** en fin de session du jour, sur ce qu'il vient de voir et de réviser.
- **Test de fin de thème**, quand il a vu tous les éléments d'un thème à un niveau. Réussi, et avec au moins 80 % des éléments acquis, le thème est **validé** à ce niveau.
- **Mini-cours** présenté automatiquement à la première rencontre de sa notion, avec son mini-exercice de vérification.

Pour cela, le contenu gagne un nouveau type : l'**exercice**, écrit par l'IA (par le MCP) ou par l'administrateur, et validé comme le reste du contenu.

Cahier des charges : « Parcours d'apprentissage quotidien » (étapes 3 et 4), « Tests et évaluation », « Mini-cours » (étape 5 et présentation automatique), « Suivi de la progression » (thème validé). Dossier technique : tables `exercises`, `tests`, `test_results` ; outils MCP `add_exercises`, `create_test`.

## Problème / état actuel

- La session du jour (`StudySessionService`) s'arrête après les cartes : ni mise en pratique, ni mini-quiz.
- Le contenu n'a que des éléments et des mini-cours (`Item`, `Lesson`) : aucun exercice, aucun test. Le mini-cours n'a pas son mini-exercice (`docs/specs/2026-12-17-revision-fsrs-design.md`, non-objectifs).
- L'état d'un élément (nouveau → maîtrisé) existe, mais aucun thème n'est « validé ».
- Il n'y a encore que 9 éléments validés : les questions doivent pouvoir se construire à partir des éléments eux-mêmes, sans attendre que l'IA ait écrit des exercices.

## Décisions (validées le 2026-12-18)

| # | Question | Proposition |
| --- | --- | --- |
| Q1 | Types d'exercice en V1 | **QCM**, **phrase à compléter**, **traduction** (français → anglais ou anglais → français, réponse tapée) et **mots à remettre dans l'ordre**. Dictée, question orale et rédaction corrigée viendront en V2 (audio et IA), comme prévu dans le cahier des charges. |
| Q2 | D'où viennent les questions | Deux sources mélangées. **Questions générées** à partir des éléments, sans rien stocker : « que veut dire… » en QCM (trois mauvaises réponses prises parmi les autres éléments du même thème et du même niveau, sinon du même niveau) et « comment dit-on… » à taper. **Exercices écrits** (Q1), liés à un ou plusieurs éléments, ou à aucun pour une règle de grammaire. Un test se fait donc dès qu'un thème a du contenu. |
| Q3 | Qui écrit les exercices | Comme les autres contenus : l'**IA par le MCP** (statut « à vérifier »), l'**administrateur** dans une nouvelle page « Exercices », et l'**import JSON**. Ils passent par la file « À valider » et le journal des actions. |
| Q4 | Mini-quiz | Proposé **une fois par jour** comme dernière étape de la session, quand au moins 3 éléments ont été vus ou révisés dans la journée : **5 à 8 questions** sur ces éléments (questions générées et exercices liés, ce qui couvre la « mise en pratique » écrite). La correction s'affiche après chaque question. **Sans effet sur FSRS** (les cartes viennent d'être notées), mais enregistré pour le tableau de bord. On peut le passer. |
| Q5 | Quand le test de fin de thème est proposé | Dès que **tous les éléments validés** du thème à ce niveau ont été **vus** (ils ont leurs cartes). Bouton « Passer le test » sur la page du thème ; grisé avant, avec le nombre d'éléments restant à voir. |
| Q6 | Composition du test | **Une question par élément**, 20 au plus (tirées au hasard au-delà), plus jusqu'à 5 exercices non liés à un élément. Formats mélangés : environ la moitié de QCM, l'autre moitié à taper ou à ordonner. Un nouveau tirage à chaque passage. |
| Q7 | Déroulé et correction | Une question à la fois, **sans correction pendant le test**. À la fin : la note, puis chaque erreur avec ma réponse, la bonne réponse et l'explication de l'exercice s'il en a une. Le test interrompu se **reprend** où on l'a laissé (il n'expire pas). |
| Q8 | Note de réussite et thème validé | **80 %** de bonnes réponses pour réussir. Un thème est **validé** à un niveau quand son test est réussi **et** qu'au moins 80 % de ses éléments sont acquis ou maîtrisés (cahier des charges). Les deux seuils sont en configuration (`Tests:PassScore`, `Tests:AcquiredShare`). La page du thème affiche « Test réussi (85 %) » puis « Thème validé ». |
| Q9 | Éléments ratés au test | Ils **repartent en révision** : la carte qui correspond à la question est notée **À revoir** par FSRS (« reconnaître » pour un QCM de sens, « produire » pour une réponse tapée ou ordonnée). Le journal des réponses note que la note vient d'un test, et ces notes ne comptent pas dans le quota de révisions du jour. Une bonne réponse ne change rien. |
| Q10 | Repasser un test | Sans limite. L'historique des passages est gardé ; la **meilleure note** décide de la réussite. |
| Q11 | Mini-cours à la première rencontre | Avant le premier élément nouveau d'un thème et d'un niveau, la session présente les **mini-cours validés** de ce thème et niveau que l'apprenant n'a pas encore vus, puis leurs exercices de vérification (corrigés tout de suite, sans note). Un mini-cours vu ne revient plus automatiquement ; il reste consultable sur la page du thème, où ses exercices sont aussi proposés. |
| Q12 | Tests de positionnement et de niveau | **Hors de cette fonctionnalité** (« prévu pour la suite » au cahier des charges). Le modèle de données les prévoit (type de test). |

## Périmètre

### A. Données (entités, migration)

- `exercises` (contenu : statut, source, version, suppression logique, journal des actions) : `theme_id`, `level`, `type` (`MultipleChoice`, `FillBlank`, `Translation`, `Reorder`), `direction` (`FrToEn`, `EnToFr`, traduction seulement), `prompt` (énoncé ; `___` marque le trou d'une phrase à compléter), `prompt_translation` (facultatif), `choices` (QCM : 3 à 5 propositions, jsonb), `answers` (réponses acceptées, la première est celle affichée ; jsonb), `explanation` (en français, facultatif), `lesson_id` (facultatif : exercice de vérification d'un mini-cours).
- `exercise_items` : lien entre un exercice et les éléments qu'il travaille (zéro, un ou plusieurs).
- `test_results` : `user_id`, `kind` (`SessionQuiz`, `ThemeEnd` ; `Placement` et `Level` réservés pour la suite), `theme_id` et `level` (test de fin de thème), `started_at`, `completed_at`, `questions` (instantané des questions et des réponses attendues, jsonb), `answers` (jsonb), `score` (pourcentage), `passed`.
- `lesson_views` : mini-cours déjà présentés à l'apprenant (`user_id`, `lesson_id`, `seen_at`).
- `review_logs` : nouvelle colonne `origin` (`Session`, `Test`).

### B. Services

- `IExerciseService` / `ExerciseService` : création, modification, suppression, liste (administration), avec les mêmes règles que les éléments (validation des champs, thème existant, éléments liés du même thème).
- `IQuestionBuilder` / `QuestionBuilder` (pur, aléa injecté pour les tests) : construit les questions d'un quiz ou d'un test (Q2, Q4, Q6) à partir des éléments et des exercices.
- `ITestService` / `TestService` : état du test d'un thème (Q5, Q8), démarrage ou reprise, enregistrement d'une réponse, fin du test (note, correction, cartes à revoir — Q9), historique.
- `StudySessionService` : nouvelles étapes `lesson` (Q11) et `quiz` (Q4).
- `AnswerChecker` réutilisé pour les réponses tapées ; QCM et mots ordonnés comparés après normalisation.
- File « À valider », import JSON et journal des actions étendus aux exercices.

### C. Contrôleurs

| Méthode | Route | Rôle | Corps / réponse |
| --- | --- | --- | --- |
| GET | `/api/themes/{id}/test?level=` | apprenant | Peut-on passer le test (éléments restant à voir), meilleure note, réussi, thème validé, passages |
| POST | `/api/themes/{id}/test` | apprenant | `level` ; démarre le test, ou reprend celui en cours ; questions **sans** les réponses |
| PUT | `/api/tests/{id}/answers/{index}` | apprenant | `answer` ; enregistre la réponse (quiz : renvoie aussi la correction) |
| POST | `/api/tests/{id}/finish` | apprenant | Note, réussite, correction de chaque question |
| GET | `/api/tests/{id}` | apprenant | Un passage (en cours ou terminé, avec sa correction) |
| GET | `/api/study/quiz` | apprenant | Le mini-quiz du jour (créé au premier appel) |
| POST | `/api/study/lessons/{id}/seen` | apprenant | Mini-cours présenté ; renvoie l'étape suivante |
| POST | `/api/exercises/{id}/check` | apprenant | `answer` → `correct`, réponse attendue, explication (exercices de mini-cours) |
| GET, POST, PUT, DELETE | `/api/admin/exercises` | admin | Gestion des exercices |
| GET, POST, PUT, DELETE | `/api/ai/exercises` | IA | Idem, tout ajout ou modification passe « à vérifier » |

Chaque apprenant ne voit que ses propres passages (404 sinon) ; l'IA n'a accès qu'à `/api/ai/*`.

### D. Frontend

- **Session** : étape « mini-cours » (le mini-cours bilingue, puis ses exercices) et étape « mini-quiz » (une question à la fois, correction immédiate, bilan court ; bouton « Passer »).
- **Module `TestsModule`** (`/tests/:id`) : en-tête avec la progression (« Question 4 sur 20 »), une question par écran, composants par format (QCM, réponse tapée, phrase à compléter, mots à ordonner par clic ou glisser), écran de résultat (note, réussite, liste des erreurs avec la bonne réponse et l'explication, « Repasser le test »).
- **Page d'un thème** : bouton « Passer le test » (ou grisé, « Encore 3 éléments à voir »), pastille « Test réussi (85 %) » ou « Thème validé » ; dans l'onglet Mini-cours, les exercices de vérification du mini-cours.
- **Administration** : page « Exercices » (liste filtrable par thème, niveau, type et statut ; formulaire adapté au type ; aperçu tel que l'apprenant le verra) ; exercices dans « À valider ».

### E. MCP

- `add_exercises` (plusieurs à la fois), `update_exercise`, `delete_exercise`, `list_exercises` (par thème et niveau).
- `get_theme_content` renvoie aussi les exercices.
- Pas d'outil `create_test` en V1 : un test se compose automatiquement (Q6).

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Thème avec moins de 4 éléments au niveau | QCM de sens complétés par des éléments du même niveau ailleurs ; s'il n'y en a pas assez, la question devient « à taper » |
| Élément supprimé ou rejeté pendant un test en cours | L'instantané des questions est gardé : le test se termine normalement |
| Nouvel élément validé après la réussite du test | Le thème reste réussi ; le bouton redevient « Passer le test » une fois le nouvel élément vu (nouvelle note possible) |
| Test démarré deux fois (deux onglets) | Le passage en cours est repris, pas dupliqué |
| Réponse envoyée à un test terminé | 409 `test.already_finished` |
| Fin demandée avec des questions sans réponse | Elles comptent comme fausses ; l'écran demande confirmation avant |
| Moins de 3 éléments vus ou révisés aujourd'hui | Pas de mini-quiz |
| Exercice QCM sans la bonne réponse parmi les choix | Refusé à l'enregistrement (`validation.invalid`) |

## Tests attendus

- **QuestionBuilder** : formats et proportions, distracteurs du même thème puis du même niveau, plafond de 20, aléa reproductible.
- **Correction** : QCM, phrase à compléter, traduction dans les deux sens, mots ordonnés, réponses acceptées multiples.
- **TestService** : test indisponible tant que tout n'est pas vu, reprise d'un test en cours, note et réussite à 80 %, cartes notées À revoir pour les erreurs (et non comptées dans le quota du jour), meilleure note, thème validé.
- **Session** : mini-cours présenté une fois avant le premier élément nouveau, mini-quiz une fois par jour à partir de 3 éléments.
- **Exercices** : création, validation des champs par type, file « À valider », import, outils MCP.
- **API** : parcours complet d'un test sur PostgreSQL ; 401, 403 (IA), 404 sur le passage d'un autre apprenant.
- **Frontend** : chaque format de question, résultat d'un test, étapes mini-cours et mini-quiz, bouton du test sur la page d'un thème, formulaire d'exercice ; captures 360 et 1280 px, clair et sombre.

## Non-objectifs

- Dictée, question orale, rédaction corrigée (V2).
- Tests de positionnement et de niveau (Q12).
- Phrases libres corrigées par une IA dans l'application.
- Tests composés à la main (`create_test`) : composition automatique seulement.
- Chronomètre et limite de temps.

## Risques et limites connues

- **Qualité des questions générées** : un QCM de sens peut proposer deux traductions proches (« cousin » et « cousine »). Les éléments d'un même thème partagent souvent un champ lexical : c'est voulu, mais une mauvaise réponse ne doit pas être une bonne réponse déguisée. Les distracteurs dont la traduction est identique à la bonne sont écartés.
- **Volume de la fonctionnalité** : elle touche le contenu (exercices, administration, MCP, import) et l'apprentissage (session, tests). Le plan la découpera en étapes livrables dans l'ordre : exercices, tests de fin de thème, mini-quiz, mini-cours.
- **Mots à remettre dans l'ordre** : une phrase peut avoir plusieurs ordres corrects ; les réponses acceptées multiples couvrent ce cas.
