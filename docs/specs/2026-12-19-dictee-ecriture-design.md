# Design — Dictée et écriture

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé, le 2026-12-19, de réaliser les fonctionnalités suivantes sans attendre son aval)

## Besoin

Cahier des charges, « À l'écrit » : écrire ce que l'on entend (dictée), rédiger de courts textes et être corrigé (erreurs expliquées, version corrigée, formulation plus naturelle) ; les erreurs doivent revenir en révision.

## Décisions

| # | Sujet | Décision |
| --- | --- | --- |
| DE1 | Page « Écrire » | Nouvelle page `/ecrire` (menu latéral, et lien depuis le profil sur mobile) avec deux onglets : « Dictée » et « Rédaction ». |
| DE2 | Dictée | 10 phrases tirées des exemples des éléments déjà vus par l'apprenant (12 mots au plus). La phrase est lue par la synthèse vocale (« Écouter », « Écouter lentement », autant de fois que voulu), jamais affichée avant la réponse. L'apprenant tape ce qu'il entend. |
| DE3 | Correction de la dictée | Côté API, mot à mot, avec la tolérance de « produire » (casse, ponctuation, contractions). Le résultat montre la phrase avec les mots manquants, en trop ou faux surlignés. Juste si tous les mots correspondent. |
| DE4 | Dictée et révision | Phrase fausse : la carte « écouter » de l'élément est notée « À revoir ». Phrase juste : rien ne change (la révision espacée reste maîtresse). |
| DE5 | Rédaction | Un sujet proposé à son niveau (5 sujets par niveau, A1 à C2, en français, avec une longueur conseillée) ou un sujet libre. Texte de 10 à 300 mots. |
| DE6 | Correction par l'IA | L'API appelle Claude (API Anthropic, SDK officiel, modèle `claude-opus-5-5`, sortie JSON structurée). Retour : version corrigée (corrections minimales), version plus naturelle, liste des erreurs (passage, correction, catégorie : grammaire, vocabulaire, orthographe, ponctuation, style ; explication en français), un commentaire encourageant de deux ou trois phrases et le niveau estimé du texte. |
| DE7 | Rédaction et révision | Pour chaque erreur dont la correction est exactement un élément du contenu publié (mot ou expression), la carte « produire » de cet élément, si l'apprenant l'a, est notée « À revoir ». Toutes les erreurs sont gardées : la fonctionnalité `faux-amis` s'en servira. |
| DE8 | Historique | Les rédactions corrigées sont gardées et listées (date, sujet, nombre d'erreurs) ; un clic rouvre la correction. |
| DE9 | Coût et abus | 10 corrections par apprenant et par jour (réglable dans la configuration). Au-delà : « Tu as atteint la limite du jour ». |
| DE10 | Clé de l'API | Clé Anthropic dans la variable d'environnement `CLAUDE_API_KEY` (`Claude__ApiKey`), jamais dans le dépôt. Sans clé, la rédaction affiche « La correction n'est pas activée » ; la dictée fonctionne. |

## Hors périmètre

- Dictée dans les tests et les sessions : les tests gardent leurs formats actuels.
- Correction de l'oral : fonctionnalité `conversations-ia`.
