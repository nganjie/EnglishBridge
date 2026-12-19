# Design — Conversations avec l'IA

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé, le 2026-12-19, de réaliser les fonctionnalités suivantes sans attendre son aval)

## Besoin

Cahier des charges, « À l'oral » et critère de réussite : tenir une conversation simple en anglais ; dialoguer avec l'IA sur des situations réelles, à l'écrit ou à voix haute, à son niveau, et voir ses erreurs corrigées. Les erreurs reviennent en révision.

## Décisions

| # | Sujet | Décision |
| --- | --- | --- |
| CI1 | Page « Parler » | Nouvelle page `/parler` (menu latéral, lien depuis le profil sur mobile). Elle liste les situations du niveau travaillé, les autres niveaux restant accessibles, et l'historique des conversations. |
| CI2 | Situations | 4 situations par niveau (A1 à C2), écrites dans le code : titre et contexte en français, rôle de l'IA et première réplique en anglais. Démarrer une conversation n'appelle donc pas l'IA. |
| CI3 | Échange | L'apprenant écrit sa réplique ou la dicte au micro (reconnaissance vocale du navigateur, le texte reste modifiable avant l'envoi). L'IA répond en anglais, en restant dans son rôle et au niveau de l'apprenant ; sa réponse peut être lue à voix haute. |
| CI4 | Corrections | Chaque réponse de l'IA corrige la réplique de l'apprenant : passage fautif, correction et explication courte en français, affichées sous la bulle de l'apprenant. Pas de correction si la réplique est juste. |
| CI5 | Modèle | Claude (SDK Anthropic officiel, `claude-opus-5-5`, effort faible pour la rapidité, sortie JSON structurée, repli côté serveur en cas de refus). Même clé que la rédaction (`CLAUDE_API_KEY`). |
| CI6 | Longueur | 20 répliques de l'apprenant au plus par conversation, 500 caractères par réplique. À la dernière, l'IA conclut et la conversation est terminée ; l'apprenant peut aussi la terminer lui-même. |
| CI7 | Quota | 60 répliques par apprenant et par jour (réglable). Au-delà : « Tu as atteint la limite du jour ». |
| CI8 | Révision | Même règle que la rédaction : une correction qui est exactement un élément publié renvoie sa carte « produire » en révision (origine « conversation »). |
| CI9 | Historique | Les conversations sont gardées (situation, date, nombre de répliques et d'erreurs) ; un clic en rouvre une, et on peut la reprendre si elle n'est pas terminée. |
| CI10 | Sans clé | « Les conversations ne sont pas activées » ; la liste des situations reste visible. |

## Hors périmètre

- Conversation vocale continue (sans appui sur le micro) et voix de l'IA générée côté serveur : la synthèse vocale du navigateur suffit.
- Note de prononciation pendant la conversation : la fonctionnalité `prononciation` s'en charge.
