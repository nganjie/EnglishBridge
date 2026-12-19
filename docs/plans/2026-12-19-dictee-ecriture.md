# Plan — Dictée et écriture

Spec : [`2026-12-19-dictee-ecriture-design.md`](../specs/2026-12-19-dictee-ecriture-design.md)
Branche : `feature/dictee-ecriture`

## Tâches

### 1. Backend — dictée
- [x] `Models/Writing` : DTO de la dictée (phrases, réponse, résultat mot à mot).
- [x] `DictationDiff` (pur) : alignement mot à mot avec la tolérance d'`AnswerChecker` ; tests.
- [x] `IWritingService.DictationAsync` / `CheckDictationAsync` : phrases des éléments vus, carte « écouter » notée « À revoir » si faux (`ReviewOrigin.Writing`) ; tests d'intégration.

### 2. Backend — rédaction
- [x] Entité `Writing` (sujet, texte, correction jsonb, date) + migration `AddWritings`.
- [x] `WritingPrompts` (pur) : 5 sujets par niveau.
- [x] `IWritingCorrector` + `ClaudeWritingCorrector` (SDK Anthropic, sortie structurée) ; `ClaudeOptions` (`ApiKey`, `DailyCorrections`).
- [x] `IWritingService` : sujets, correction (quota, longueur), historique, erreurs renvoyées en révision ; tests avec un correcteur factice.
- [x] `WritingController` (`api/writing`).

### 3. Frontend
- [x] `core/api/writing-api.ts` et modèles.
- [x] Module `writing` chargé à la demande (`/ecrire`) : onglets Dictée et Rédaction, historique ; tests.
- [x] Entrée de menu et lien depuis le profil.

### 4. Documentation et livraison
- [x] GLOSSARY, ARCHITECTURE, DEPLOIEMENT (`CLAUDE_API_KEY`), `deploy/.env.example`, `docker-compose.yml`.
- [x] Vérifications (tests, build, lints, captures), PR vers `develop`, fusion.

## Écarts

- Quota quotidien compté sur la journée UTC (pas sur le fuseau de l'apprenant) : plus simple, sans effet notable pour une limite de 10.
- Les refus de l'IA passent par le repli côté serveur de l'API Anthropic (`fallbacks: "default"`) ; un refus maintenu ou une panne renvoie « La correction n'a pas abouti » sans consommer de correction.
- La correction réelle par Claude n'a pas été essayée dans l'environnement de développement (pas d'accès réseau à l'API Anthropic) : elle est testée avec un correcteur factice, et la forme du schéma JSON est vérifiée.
