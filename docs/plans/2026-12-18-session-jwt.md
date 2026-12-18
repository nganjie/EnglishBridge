# Session par jeton JWT seul — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** la session repose uniquement sur le JWT ; plus de jeton de renouvellement ni de cookie.

**Spec :** `docs/specs/2026-12-18-session-jwt-design.md`

**Branche :** `feature/session-jwt` (depuis `develop`)

---

### Tâche 1 : API

- [x] Tests d'abord (contrôleur et services de comptes) : `refresh` avec le JWT, déconnexion qui invalide le jeton, aucun cookie.
- [x] `TokenService` réduit au JWT ; `AccountService` (`RefreshAsync(userId)`, `LogoutAsync(userId)` change le tampon) ; `AccountController` sans cookie ni `X-Requested-With` ; `UserAdminService` ; CORS sans cookies.
- [x] Entité `RefreshToken` supprimée, migration `RemoveRefreshTokens`.
- [x] Commit `feat(session-jwt): l'API n'utilise plus que le jeton JWT`.

### Tâche 2 : frontend

- [x] `AuthService` : stockage (`localStorage` / `sessionStorage`), rétablissement au démarrage, renouvellement programmé ; intercepteur : 401 → connexion ; plus de `withCredentials`.
- [x] Tests, puis commit `feat(session-jwt): session gardée dans le navigateur`.

### Tâche 3 : vérification, documentation, PR

- [x] Parcours dans un navigateur (API + site en local) : inscription, rechargement, aucun cookie, jeton invalide → connexion. Les fichiers de déploiement ne changent que d'un commentaire.
- [x] `ARCHITECTURE.md`, `DEPLOIEMENT.md`, `FRONTEND.md`, specs `comptes` et `conteneur-frontend` (renvoi vers celle-ci) ; spec « Implémentée ».
- [x] PR vers `develop`.
