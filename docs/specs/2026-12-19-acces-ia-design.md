# Design — Accès de l'IA

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités 25 à 29 sans son aval)

## Besoin

Couper ou rétablir l'accès de l'IA d'un clic dans l'administration, sans toucher au VPS (cahier des charges : contrôle de l'IA). Jusqu'ici il fallait changer le jeton dans `deploy/.env` et redémarrer l'API.

## Décisions

| # | Décision |
| --- | --- |
| IA1 | Un interrupteur « Accès de l'IA » sur une nouvelle page **Administration > Réglages**. Il est enregistré en base dans `platform_settings`, une table d'une seule ligne qui accueillera aussi les réglages de la plateforme (fonctionnalité suivante). Ouvert par défaut. |
| IA2 | Quand l'accès est coupé, l'API refuse toute requête portant le jeton de l'IA : 403, code `auth.ai_disabled`. Le refus est immédiat (lu à chaque requête de l'IA, sans cache) et ne demande aucun redémarrage. Le serveur MCP transmet ce refus à l'IA. |
| IA3 | Le jeton lui-même reste valable : rétablir l'accès suffit. Changer `AI_TOKEN` reste la réponse à une fuite du jeton. |
| IA4 | Routes `GET /api/admin/settings` et `PUT /api/admin/settings/ai-access` (`{ "enabled": bool }`), réservées à l'administrateur. La page affiche l'état et la date du dernier changement. |
