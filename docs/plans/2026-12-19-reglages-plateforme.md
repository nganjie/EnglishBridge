# Plan — Réglages de la plateforme

Spec : [`2026-12-19-reglages-plateforme-design.md`](../specs/2026-12-19-reglages-plateforme-design.md) · Branche : `feature/reglages-plateforme`

## Tâches

- [x] 1. `PlatformSettings` : cinq colonnes facultatives ; migration `AddPlatformLimits` ; `Learning:DefaultAccent` dans la configuration.
- [x] 2. `IPlatformSettingsService` : valeurs en vigueur (`GetLimitsAsync`), enregistrement validé, réglages publics.
- [x] 3. Session, écrits et conversations lisent les valeurs en vigueur au lieu de la configuration.
- [x] 4. Routes `PUT api/admin/settings/limits` et `GET api/settings` (sans connexion).
- [x] 5. Tests backend : valeurs enregistrées puis appliquées, valeur par défaut non retenue, validation de chaque champ, réglages publics sans connexion ; tests existants adaptés (`TestSettings`).
- [x] 6. Frontend : formulaire dans la page Réglages (champs, accent UK/US, valeurs par défaut), accent par défaut appliqué au démarrage ; tests.
- [x] 7. Documentation : spec, plan, feuille de route, glossaire.

## Écarts

- La durée d'une session n'est pas un réglage : la session n'a pas de durée fixe, elle dépend des quotas de nouveaux mots et de révisions.
