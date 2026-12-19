# Design — Charte éditoriale

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser la fonctionnalité 30)

## Besoin

L'IA doit commencer à alimenter la plateforme en s'inspirant des meilleures références et en produisant un contenu de qualité, pour que l'application serve vraiment à apprendre. Jusqu'ici, ses consignes tenaient en quelques lignes : ni programme par niveau, ni exemple de bon contenu, ni critères de qualité, ni retour sur ses erreurs.

## Décisions

| # | Décision |
| --- | --- |
| CE1 | Une **charte éditoriale** en Markdown (`EnglishBridge.Mcp/Guides/charte-editoriale.md`, en français), embarquée dans le serveur MCP : références (CECRL, English Vocabulary Profile et English Grammar Profile, Oxford 3000/5000, grammaires et dictionnaires pour apprenants, sources d'immersion), règle du droit d'auteur (aucun texte recopié), programme des domaines et thèmes par niveau, volumes visés, méthode de travail, liste de contrôle par nature de contenu, exemples de référence au format des outils, causes de rejet. |
| CE2 | Servie à toute IA, sans recopie par le propriétaire : outil `get_editorial_guide`, ressource MCP `englishbridge://guides/charte-editoriale`, et consignes du serveur qui demandent de la lire avant tout ajout. |
| CE3 | Quatre **scénarios prêts à l'emploi** (prompts MCP) : `fill_level` (remplir les thèmes incomplets d'un niveau), `fill_theme` (compléter un thème à un niveau), `cover_mistakes` (erreurs fréquentes → « Faux amis et pièges »), `add_saved_words` (mots gardés en immersion). |
| CE4 | **État d'avancement** : `GET api/ai/coverage?level=` et l'outil `get_coverage`. Pour chaque thème : éléments, mini-cours, exercices et ressources validés ou à vérifier (le rejeté ne compte pas), nombre à vérifier, et ce qui manque pour atteindre 15 éléments, 1 mini-cours, 8 exercices et 1 ressource par thème et par niveau (`CoverageTargets`). |
| CE5 | **Motif de rejet** : champ facultatif (500 caractères) envoyé avec un rejet depuis l'écran « À valider », stocké sur le contenu (`RejectionReason`) et effacé à la validation. L'IA lit les rejets récents avec `GET api/ai/rejections` et l'outil `list_rejections` (100 au plus, les plus récents d'abord). |
| CE6 | La charte guide l'IA ; elle n'est pas imposée par l'API. Une règle ne passe dans l'API que si elle doit être bloquante. La relecture « À valider » reste le contrôle final. |
| CE7 | Stratégie de remplissage : le socle A1 de tous les domaines prioritaires d'abord, puis A2, puis B1. |

## Hors périmètre

- Contrôles automatiques plus stricts de l'API (phonétique obligatoire pour l'IA, nombre minimal d'exemples) : à décider après les premiers lots relus.
- Affichage du motif dans la liste « Rejetés » de l'administration.
