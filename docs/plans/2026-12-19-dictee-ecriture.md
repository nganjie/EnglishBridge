# Plan — Dictée et écriture

Spec : [`2026-12-19-dictee-ecriture-design.md`](../specs/2026-12-19-dictee-ecriture-design.md)
Branche : `feature/dictee-ecriture`

## Tâches

### 1. Backend — dictée
- [ ] `Models/Writing` : DTO de la dictée (phrases, réponse, résultat mot à mot).
- [ ] `DictationDiff` (pur) : alignement mot à mot avec la tolérance d'`AnswerChecker` ; tests.
- [ ] `IWritingService.DictationAsync` / `CheckDictationAsync` : phrases des éléments vus, carte « écouter » notée « À revoir » si faux (`ReviewOrigin.Writing`) ; tests d'intégration.

### 2. Backend — rédaction
- [ ] Entité `Writing` (sujet, texte, correction jsonb, date) + migration `AddWritings`.
- [ ] `WritingPrompts` (pur) : 5 sujets par niveau.
- [ ] `IWritingCorrector` + `ClaudeWritingCorrector` (SDK Anthropic, sortie structurée) ; `ClaudeOptions` (`ApiKey`, `DailyCorrections`).
- [ ] `IWritingService` : sujets, correction (quota, longueur), historique, erreurs renvoyées en révision ; tests avec un correcteur factice.
- [ ] `WritingController` (`api/writing`).

### 3. Frontend
- [ ] `core/api/writing-api.ts` et modèles.
- [ ] Module `writing` chargé à la demande (`/ecrire`) : onglets Dictée et Rédaction, historique ; tests.
- [ ] Entrée de menu et lien depuis le profil.

### 4. Documentation et livraison
- [ ] GLOSSARY, ARCHITECTURE, DEPLOIEMENT (`CLAUDE_API_KEY`), `deploy/.env.example`, `docker-compose.yml`.
- [ ] Vérifications (tests, build, lints, captures), PR vers `develop`, fusion.
