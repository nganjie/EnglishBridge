# Design — Rappels par notification

Date : 2026-12-18
Statut : Implémentée (N1 à N10 validées le 2026-12-18)
Branche : `feature/rappels`
Plan : `docs/plans/2026-12-18-rappels.md`

## Objectif

Cahier des charges, « Rappels et défis » : « Un rappel quotidien, à l'heure que je choisis, m'invite à faire ma session. » Dossier technique : « Notifications push de la PWA ». Le bilan hebdomadaire existe déjà sur la page Progression (spec tableau-de-bord, T11) ; il manque seulement de le signaler.

## Problème / état actuel

- Le site n'est pas une PWA installable : pas de manifeste, pas de service worker (`EnglishBridge.Web/public/` ne contient que `favicon.ico`).
- Aucune préférence de rappel, aucune notification, rien qui tourne en arrière-plan dans l'API.
- Le bilan de la semaine (`DashboardService`, `WeekSummaryDto`) est calculé à l'ouverture de la page Progression.

## Décisions (validées le 2026-12-18)

| # | Question | Proposition |
| --- | --- | --- |
| N1 | Canal | **Notification push du navigateur** (norme Web Push), sans e-mail ni SMS : rien à payer, aucun service tiers. Elle arrive même site fermé, sur ordinateur et Android. Sur iPhone, seulement si le site est **ajouté à l'écran d'accueil** (iOS 16.4 et plus) : le profil l'explique. |
| N2 | PWA | Le site devient **installable** : manifeste (nom, icônes, couleurs) et service worker d'Angular (`@angular/service-worker`), qui reçoit les notifications et met en cache le site pour qu'il s'ouvre plus vite. Pas de mode hors ligne complet (hors périmètre). |
| N3 | Réglages | Dans le **profil**, bloc « Rappels » : interrupteur « Rappel quotidien », **heure** (par pas de 15 minutes, 19 h 00 par défaut), **jours** (tous les jours par défaut, cases L M M J V S D), interrupteur « Bilan de la semaine ». Activer demande l'autorisation du navigateur. Bouton « Envoyer un essai ». |
| N4 | Fuseau | Le fuseau du navigateur est enregistré avec les réglages ; l'heure choisie est l'heure locale de l'apprenant. |
| N5 | Appareils | Un abonnement **par appareil** (navigateur). Tous les appareils abonnés reçoivent le rappel. Un abonnement refusé par le service push (expiré, désinstallé) est supprimé tout seul. « Désactiver sur cet appareil » le supprime. |
| N6 | Quand on n'envoie pas | Pas de rappel si l'apprenant a **déjà répondu à au moins une carte aujourd'hui**, ou s'il n'a **rien à faire** (aucune carte due, aucun élément nouveau présentable). Au plus **un rappel par jour**. |
| N7 | Texte du rappel | Titre « C'est l'heure de ta session », texte selon le cas : « 12 cartes à réviser et 5 mots nouveaux » ; série en cours : « … — garde ta série de 6 jours ». Un clic ouvre `/session`. |
| N8 | Bilan de la semaine | Si l'option est active, **le lundi à l'heure du rappel** : « Ton bilan de la semaine : 4 jours d'étude, 23 mots acquis ». Un clic ouvre `/progression`. Pas envoyé si la semaine passée est vide. Le même jour, le rappel reste envoyé séparément. |
| N9 | Envoi | Un **service d'arrière-plan dans l'API** se réveille chaque minute, cherche les rappels dus (heure locale atteinte, pas encore envoyé aujourd'hui) et les envoie. Les clés VAPID sont fournies par variables d'environnement (`Push__PublicKey`, `Push__PrivateKey`, `Push__Subject`) ; sans clés, les rappels sont désactivés et le profil le dit. |
| N10 | Défis hebdomadaires | **Hors de cette fonctionnalité** : ils demandent de corriger de l'oral et de l'écrit libres (conversations IA, prononciation). |

## Périmètre

### A. Données

- `reminder_settings` (une ligne par apprenant) : `enabled`, `time` (heure locale), `days` (jours de la semaine), `time_zone`, `weekly_report`, `last_reminder_on`, `last_report_on` (dates locales du dernier envoi).
- `push_subscriptions` : `user_id`, `endpoint` (unique), clés `p256dh` et `auth`, `user_agent` (pour l'afficher : « Chrome sur Android »), `created_at`, `last_success_at`.

### B. Services

- `IReminderService` / `ReminderService` : lecture et enregistrement des réglages, abonnement et désabonnement d'un appareil, essai.
- `IReminderComposer` (pur) : texte du rappel et du bilan (N7, N8), et décision d'envoi (N6).
- `IPushSender` / `PushSender` : envoi Web Push (bibliothèque `WebPush`), suppression des abonnements expirés (codes 404 et 410).
- `ReminderWorker` (`BackgroundService`, dans `Extensions/` pour le câblage) : appelle `IReminderService.SendDueAsync` chaque minute.

### C. Contrôleurs

| Méthode | Route | Rôle | Corps / réponse |
| --- | --- | --- | --- |
| GET | `/api/reminders` | apprenant | Réglages, clé publique VAPID, appareils abonnés, rappels disponibles ou non |
| PUT | `/api/reminders` | apprenant | `enabled`, `time`, `days`, `time_zone`, `weekly_report` |
| POST | `/api/reminders/subscriptions` | apprenant | Abonnement du navigateur (`endpoint`, `keys`) |
| DELETE | `/api/reminders/subscriptions?endpoint=` | apprenant | Désabonne cet appareil |
| POST | `/api/reminders/test` | apprenant | Envoie une notification d'essai à tous ses appareils |

### D. Frontend

- Manifeste, icônes, service worker (`ngsw-config.json`), activés en production seulement.
- `PushService` (`core/`) : autorisation, abonnement via `SwPush`, clic sur une notification → navigation.
- Profil : bloc « Rappels » (N3), état de l'autorisation (refusée : comment la réactiver), aide iPhone.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Autorisation refusée par le navigateur | L'interrupteur revient à l'arrêt, message « Notifications bloquées pour ce site » |
| Navigateur sans Web Push | Bloc « Rappels » remplacé par « Ce navigateur ne permet pas les rappels » |
| API redémarrée à l'heure du rappel | Envoyé à la reprise si l'heure est passée de moins de 2 heures ; sinon sauté pour la journée |
| Changement d'heure (été / hiver) | L'heure locale reste la même (calcul avec le fuseau IANA) |
| Plusieurs instances de l'API | Une seule en production ; l'envoi marque le jour avant d'envoyer pour ne jamais envoyer deux fois |

## Tests attendus

- Composition : textes, cas « rien à faire », « déjà fait aujourd'hui », série, bilan vide.
- Échéance : heure locale, jours choisis, fuseaux, changement d'heure, rattrapage de 2 heures, un envoi par jour.
- Abonnements : ajout, doublon, suppression d'un abonnement expiré, isolement entre apprenants.
- API : réglages, abonnement, essai (expéditeur simulé) ; 401, 400.
- Frontend : bloc Rappels (états : non pris en charge, bloqué, actif), abonnement simulé ; captures 360 et 1280 px.

## Non-objectifs

- E-mail, SMS, notifications natives d'une application mobile.
- Mode hors ligne complet.
- Défis hebdomadaires (N10).
