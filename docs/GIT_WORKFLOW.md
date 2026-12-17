# Branches, commits et versions

## Branches

| Branche | Rôle | Qui y écrit |
| --- | --- | --- |
| `main` | Version en production. Chaque fusion est étiquetée `vX.Y.Z`. | Fusion depuis `develop` par PR, par le propriétaire |
| `develop` | Branche d'intégration : c'est la base de travail de tout le monde. | Fusion des branches de fonctionnalité par PR |
| `feature/<slug>` | Une grande fonctionnalité, avec sa spec et son plan. | Développement |
| `fix/<slug>` | Correction d'un bug hors fonctionnalité en cours. | Développement |
| `chore/<slug>` | Outillage, dépendances, documentation seule. | Développement |

Règles :

- Aucune branche nommée d'après un outil ou une personne (`claude/…`, `test-jean`…) : le nom dit **ce que fait** la branche.
- `<slug>` en kebab-case, identique à celui de la spec et du plan (`feature/revision-fsrs`).
- Une branche part de `develop` à jour et revient dans `develop` par une pull request.
- On ne pousse jamais directement sur `main`. Sur `develop`, seulement pour la documentation de pilotage (specs, plans, conventions) quand elle ne s'accompagne d'aucun code.
- On ne réécrit pas l'historique d'une branche partagée (`push --force` interdit sur `main` et `develop`).

## Commits

Format [Conventional Commits](https://www.conventionalcommits.org/fr/), message en **français** :

```
<type>(<portée>): <résumé à l'impératif, sans point final>

<corps facultatif : le pourquoi, pas le comment>
```

| Type | Usage |
| --- | --- |
| `feat` | Nouvelle capacité |
| `fix` | Correction de bug |
| `refactor` | Restructuration sans changement de comportement |
| `test` | Ajout ou correction de tests seuls |
| `docs` | Documentation seule |
| `chore` | Outillage, dépendances, configuration |
| `ci` | Pipeline GitHub Actions |

Portées courantes : `api`, `domain`, `mcp`, `web`, `admin`, `db`, `deploy`, `docs`, ou le slug de la fonctionnalité.

Exemples :

```
feat(revision-fsrs): calcule la prochaine échéance d'une carte
fix(api): renvoie 409 au lieu de 500 sur un doublon
docs(specs): ajoute la spec du serveur MCP
```

Un commit = une étape cohérente qui compile et dont les tests passent ; en pratique, une tâche du plan ou une étape de tâche.

## Pull requests

- Titre au format d'un commit (`feat(contenu): modèle de contenu et import du cours`).
- Description : lien vers la spec et le plan, résumé des changements, écarts par rapport au plan, comment vérifier.
- Conditions de fusion : CI verte, plan coché, spec à jour (`Implémentée`).
- Fusion dans `develop` par **squash** : une fonctionnalité = un commit lisible dans `develop`. Le détail reste visible dans la PR.

## Versions

- Version sémantique `MAJEUR.MINEUR.CORRECTIF`, portée par le `package.json` du frontend et `Directory.Build.props` du backend (même numéro).
- Incrément une seule fois par PR vers `main` : `MINEUR` pour de nouvelles fonctionnalités, `CORRECTIF` pour des corrections seules.
- La version 1 du cahier des charges correspond à `1.0.0`.
