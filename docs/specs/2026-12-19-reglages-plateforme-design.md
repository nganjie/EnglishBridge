# Design — Réglages de la plateforme

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités 25 à 29 sans son aval)

## Besoin

Régler à l'écran les principales limites de la plateforme (cahier des charges : paramètres). Jusqu'ici elles n'étaient que dans la configuration du serveur (`Learning`, `Claude`), à changer sur le VPS.

## Décisions

| # | Décision |
| --- | --- |
| RP1 | Cinq réglages sur la page **Administration > Réglages**, sous l'accès de l'IA : nouveaux mots par jour (1 à 50), révisions par jour au plus (10 à 1 000), corrections d'écrits par apprenant et par jour (0 à 100), répliques de conversation par apprenant et par jour (0 à 500), accent de lecture par défaut (UK ou US). |
| RP2 | La configuration du serveur reste la valeur **par défaut**, affichée sous chaque champ. Les réglages enregistrés dans `platform_settings` la remplacent. Une valeur égale à celle de la configuration n'est pas retenue : elle suivra la configuration si celle-ci change. « Valeurs par défaut » remet le formulaire sur la configuration. |
| RP3 | Les réglages s'appliquent dès la requête suivante, sans redémarrage : quotas de la session, corrections et conversations. |
| RP4 | L'accent par défaut vaut pour l'apprenant qui n'a pas encore choisi le sien (son choix reste dans le navigateur). Il est lu sans connexion : `GET /api/settings`. |
| RP5 | Route `PUT /api/admin/settings/limits` (tous les champs obligatoires, erreurs par champ dans `validation.invalid`) ; `GET /api/admin/settings` renvoie aussi les valeurs en vigueur et les valeurs par défaut. |
