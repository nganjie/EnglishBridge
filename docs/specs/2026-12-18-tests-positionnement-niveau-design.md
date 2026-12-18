# Design — Tests de positionnement et de niveau

Date : 2026-12-18
Statut : Implémentée (P1 à P10 validées le 2026-12-18)
Branche : `feature/tests-positionnement-niveau`
Plan : `docs/plans/2026-12-18-tests-positionnement-niveau.md`

## Objectif

Deux tests prévus au cahier des charges (« Tests et évaluation ») :

- **Test de positionnement**, au tout début : situer mon niveau de départ et ne pas refaire ce que je sais déjà.
- **Test de niveau**, quand tous les thèmes d'un niveau sont validés : valider le niveau et débloquer le suivant.

## Problème / état actuel

- `TestKind.Placement` et `TestKind.Level` existent déjà (`EnglishBridge.Models/Tests/TestKind.cs`) mais ne servent pas ; seuls le mini-quiz et le test de fin de thème sont en place (`TestService`, `QuestionBuilder`).
- Le niveau de départ (`User.StartingLevel`) est choisi à l'inscription, sans vérification. Il ne sert qu'au tableau de bord (`DashboardCalculator.Standing`).
- La session du jour présente les nouveaux éléments en partant du niveau le plus bas qui a du contenu (`StudySessionService.NextNewItemAsync`) : un apprenant B1 reçoit d'abord tout l'A1.
- Rien ne « valide » un niveau : le niveau actuel du tableau de bord se déduit seulement de la part d'éléments acquis.

## Décisions (validées le 2026-12-18)

| # | Question | Proposition |
| --- | --- | --- |
| P1 | Quand proposer le positionnement | Juste après l'inscription, un écran propose « Faire le test de positionnement (10 min environ) » ou « Commencer au niveau choisi ». On peut le faire plus tard depuis le profil, et le **refaire** à tout moment. |
| P2 | Déroulé du positionnement | **Adaptatif par paliers** : on commence toujours en A1, **10 questions par niveau**. Au moins **80 %** → palier suivant. En dessous → le test s'arrête. Un niveau sans contenu est sauté. Au plus 60 questions, en pratique 10 à 30. |
| P3 | Questions du positionnement | Le `QuestionBuilder` existant, sur les éléments et exercices **validés** du niveau, tous thèmes confondus, mêmes formats qu'un test de thème (environ moitié QCM, moitié à taper ou ordonner). Pas de correction pendant le test, comme un test de thème. |
| P4 | Résultat du positionnement | Le niveau de départ devient **le premier palier raté** (ou C2 si tout est réussi). Il remplace `StartingLevel`. L'écran de résultat montre chaque palier (A1 92 %, A2 85 %, B1 60 %) et le niveau retenu, sans la liste des erreurs. |
| P5 | « Ne pas refaire ce que je sais déjà » | La session du jour ne présente plus d'éléments nouveaux **sous le niveau de départ**. Ils restent accessibles depuis la page d'un thème (« Apprendre ce niveau »). Le positionnement **ne crée aucune carte de révision** et n'en note aucune. |
| P6 | Quand le test de niveau est proposé | Quand **tous les thèmes qui ont du contenu à ce niveau sont validés** (test de fin de thème réussi et 80 % d'éléments acquis, règle existante). Avant : bouton grisé avec « Encore 3 thèmes à valider ». Un niveau sous le niveau de départ n'a pas de test (il est considéré comme acquis, comme aujourd'hui au tableau de bord). |
| P7 | Composition du test de niveau | **30 questions** tirées sur tous les thèmes du niveau (au moins une par thème), plus jusqu'à 5 exercices non liés à un élément. Même déroulé et même correction finale que le test de fin de thème (reprise s'il est interrompu, erreurs détaillées à la fin). |
| P8 | Réussite et effets du test de niveau | **80 %** (`Tests:PassScore`). Réussi → le niveau est **validé** : tableau de bord (« B1 validé »), page Parcours. Les questions ratées renvoient leur carte en révision (« À revoir », hors quota), comme un test de thème. Repassable sans limite, la meilleure note compte. |
| P9 | « Débloquer le suivant » | La session du jour ne présente les éléments nouveaux du niveau N+1 **qu'une fois le niveau N validé** (ou s'il est sous le niveau de départ). Le niveau suivant n'est pas caché : on peut toujours ouvrir ses thèmes et choisir « Apprendre ce niveau » (le focus existant passe outre). Si le niveau N n'a plus rien de nouveau et que son test n'est pas réussi, la session ne propose que les révisions, et l'accueil affiche « Passe le test A2 pour continuer ». |
| P10 | Où sont les tests | Une page **« Tests »** (`/tests`) : positionnement (dernier résultat, « Refaire »), puis un bloc par niveau (A1 à C2) avec son état : à venir, « Encore N thèmes à valider », « Passer le test », « Validé (88 %) ». Le passage d'un test réutilise l'écran existant `/tests/:id`. |

## Périmètre

### A. Données

- Pas de nouvelle table : `test_results` sert déjà (`kind` = `Placement` ou `Level`, `level` pour un test de niveau).
- Positionnement : l'instantané des questions est construit **palier par palier** ; le passage garde le palier en cours et le score de chaque palier (jsonb).
- Niveau validé : déduit de `test_results` (`kind = Level`, `passed`), comme un thème réussi.

### B. Services

- `IPlacementService` / `PlacementService` : démarrer ou reprendre, répondre, passer au palier suivant ou terminer, résultat (P2, P4). Met à jour `StartingLevel`.
- `TestService` : test de niveau (disponibilité P6, composition P7, fin P8) à côté du test de thème.
- `QuestionBuilder` : tirage sur un niveau entier (tous thèmes, au moins une question par thème).
- `StudySessionService.NextNewItemAsync` : règles P5 et P9.
- `ILevelService` (ou méthode de `TestService`) : état de chaque niveau (à venir, thèmes restants, réussi), utilisé par la page Tests, l'accueil et le tableau de bord.
- `DashboardCalculator.Standing` : un niveau validé par son test compte comme acquis.

### C. Contrôleurs

| Méthode | Route | Rôle | Corps / réponse |
| --- | --- | --- | --- |
| GET | `/api/tests/overview` | apprenant | Dernier positionnement, état de chaque niveau (P10) |
| POST | `/api/placement` | apprenant | Démarre ou reprend le positionnement ; questions du palier en cours sans réponses |
| POST | `/api/placement/{id}/next` | apprenant | Clôt le palier : questions du palier suivant, ou résultat final |
| POST | `/api/levels/{level}/test` | apprenant | Démarre ou reprend le test de niveau |
| PUT, POST, GET | `/api/tests/{id}/…` | apprenant | Réponses, fin, lecture : routes existantes |

### D. Frontend

- Écran après l'inscription (P1).
- Page « Tests » (`/tests`) dans le menu, et passage du positionnement (paliers, résultat).
- Test de niveau sur l'écran de test existant.
- Accueil : message « Passe le test A2 pour continuer » (P9). Tableau de bord : niveaux validés. Profil : « Refaire le test de positionnement ».

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Aucun contenu validé | Le positionnement n'est pas proposé ; message « Pas encore assez de contenu » |
| Palier avec moins de 10 éléments | On prend ce qu'il y a ; moins de 4 questions possibles → palier sauté |
| Positionnement refait plus bas | Le niveau de départ baisse ; les cartes déjà créées restent |
| Contenu ajouté à un niveau validé | Le niveau reste validé ; les nouveaux éléments sont présentés normalement |
| Test de niveau demandé trop tôt | 409 `test.not_available` |

## Tests attendus

- Positionnement : paliers, arrêt au premier palier raté, niveau sauté sans contenu, niveau de départ mis à jour, aucune carte créée.
- Test de niveau : disponibilité, composition (au moins une question par thème), réussite, cartes « À revoir », meilleure note.
- Session : rien sous le niveau de départ, rien du niveau suivant avant validation, focus qui passe outre.
- API : parcours complets sur PostgreSQL ; 401, 404, 409.
- Frontend : page Tests, positionnement, écran après inscription ; captures 360 et 1280 px.

## Non-objectifs

- Positionnement oral ou par dictée (V2).
- Certification ou équivalence avec un examen officiel.
- Adaptation question par question (type CAT) : paliers fixes seulement.
