# Design — Révision à la demande et carte « écouter »

Date : 2026-12-18
Statut : Implémentée (A1 à A8 validées le 2026-12-18)
Dépend de : `revision-fsrs`, `consultation-audio`
Branche : `feature/revision-a-la-demande`
Plan : `docs/plans/2026-12-18-revision-a-la-demande.md`

## Objectif

En plus de la session du jour, l'apprenant peut **réviser quand il veut** : un thème à un niveau, un niveau entier, ou ses erreurs récentes. Et chaque élément se révise sous un troisième angle, **écouter** : il entend le mot ou l'expression et l'écrit.

Cahier des charges : « Révision » (« je peux réviser à la demande un thème, un niveau ou la liste de mes erreurs récentes » ; compétence « écouter : j'entends le mot et je l'écris »).

## Décisions

| # | Question | Proposition |
| --- | --- | --- |
| A1 | Choix proposés | Une page **Réviser** (entrée du menu, route `/reviser`) avec trois choix : **un thème** (liste des thèmes déjà commencés, avec leur niveau), **un niveau** (A1 à C2, seulement ceux déjà commencés), **mes erreurs récentes** (avec leur nombre). La page d'un thème a aussi un bouton « Réviser ce niveau ». |
| A2 | Contenu d'une séance | Uniquement des éléments **déjà vus** (ils ont des cartes) : la révision à la demande n'apporte jamais de contenu nouveau. **20 cartes au plus**, les plus fragiles d'abord (stabilité la plus faible), toutes compétences mélangées. On peut relancer une séance autant de fois qu'on veut. |
| A3 | Erreurs récentes | Les cartes notées **« À revoir »** au cours des **14 derniers jours** (session du jour ou à la demande), la plus récente erreur d'abord. Une carte en sort quand sa dernière réponse est juste. |
| A4 | Effet sur la planification | Chaque réponse passe par **FSRS comme une révision normale** (FSRS sait traiter une révision en avance : une carte bien sue gagne peu, une carte ratée revient vite). La séance ne compte pas dans le plafond des 100 révisions du jour. |
| A5 | Carte « écouter » | L'audio est joué automatiquement (réécoute normale et ralentie possible) ; ni le texte ni la phonétique ne sont affichés. L'apprenant **tape ce qu'il a entendu**, avec la même vérification tolérante que « produire » (casse, ponctuation, contractions) et les mêmes boutons de note. Après la réponse : texte, phonétique et sens. |
| A6 | « Écouter » dans la session du jour | Un élément présenté reçoit désormais **trois cartes** (reconnaître, produire, écouter) ; la carte « écouter » arrive après « produire » dans la session. Pour les éléments déjà vus, une migration crée leur carte « écouter », due tout de suite : elles s'étalent sur les jours suivants grâce au plafond des 100 révisions. |
| A7 | États d'un élément | **Inchangés** : calculés sur « reconnaître » et « produire » seulement. La nouvelle carte « écouter » ne fait pas redescendre un élément déjà acquis, ni la validation d'un thème. |
| A8 | Sans audio | Si l'appareil ne peut lire aucun audio (pas de synthèse vocale et pas d'enregistrement), la carte « écouter » s'affiche comme une carte « produire » (le français est montré). |

## Périmètre

### Backend

- `ReviewSkill.Listen` (déjà prévu dans le modèle) utilisé ; migration qui crée les cartes « écouter » des éléments déjà vus.
- `IStudySessionService` : création des trois cartes ; carte « écouter » dans la file du jour.
- Nouveau `IPracticeService` / `PracticeService` : choix disponibles (thèmes et niveaux commencés, nombre d'erreurs récentes), construction d'une séance, réponse à une carte de séance (FSRS sans contrôle d'échéance, A4).
- `PracticeController` (apprenant) :

| Méthode | Route | Rôle |
| --- | --- | --- |
| GET | `/api/practice/options` | Thèmes et niveaux commencés, nombre d'erreurs récentes |
| POST | `/api/practice/sessions` | `scope` (`theme`, `level`, `mistakes`), `theme_id`, `level` → liste de cartes (au plus 20) |
| POST | `/api/practice/cards/{id}/answer` | Note ou réponse tapée → correction et nouvel état |

### Frontend

- Page **Réviser** (`PracticeModule`, `/reviser`) : les trois choix, puis la séance avec les cartes existantes (reconnaître, produire) et la nouvelle carte écouter, puis un bilan court (cartes revues, réussite) avec « Recommencer » et « Retour ».
- Carte **écouter** réutilisée par la session du jour.
- Entrée « Réviser » dans le menu ; bouton « Réviser ce niveau » sur la page d'un thème.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Aucun élément vu dans le choix (thème ou niveau pas commencé) | Choix absent de la page ; appel direct : séance vide, message « Rien à réviser ici pour l'instant » |
| Aucune erreur récente | Choix « mes erreurs » affiché grisé avec 0 |
| Élément retiré (supprimé, rejeté, à vérifier) | Ses cartes sont ignorées, comme dans la session du jour |
| Carte d'un autre apprenant | 404 |
| Double envoi de la même réponse | La seconde est refusée (409), l'écran passe à la carte suivante |

## Tests attendus

- **Séance** : thème, niveau, erreurs (fenêtre de 14 jours, sortie après une réponse juste), plafond de 20, ordre par fragilité, contenu non vu exclu.
- **FSRS** : réponse en avance enregistrée, hors plafond du jour.
- **Écouter** : trois cartes à la présentation, migration des éléments déjà vus, états inchangés.
- **API** : 401 sans connexion, 403 pour l'IA, 404 sur la carte d'un autre.
- **Frontend** : page Réviser, séance, carte écouter (juste, fausse, sans audio), bilan ; captures 360 et 1280 px.

## Non-objectifs

- Carte « prononcer » (reconnaissance vocale) : fonctionnalité `prononciation-shadowing`.
- Dictée de phrases complètes : avec la même fonctionnalité ou plus tard.
