# <Nom de la fonctionnalité> — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** une phrase.

**Architecture :** les pièces créées ou modifiées et comment elles s'assemblent.

**Spec :** `docs/specs/AAAA-MM-JJ-<slug>-design.md`

**Branche :** `feature/<slug>` (depuis `develop`)

**Stack concernée :** .NET 10 / EF Core 10 (Npgsql) / xUnit / Angular / PostgreSQL.

## Écarts par rapport à la spec (décidés à la planification)

1. *Aucun* — ou : l'écart, sa raison.

## Contraintes globales

Rappels des conventions qui comptent pour ce plan (renvoyer à `docs/*.md`, ne pas les recopier en entier).

---

### Tâche 1 : <titre>

**Fichiers :**
- Créer : `chemin`
- Modifier : `chemin`

**Interfaces :**
- Produit : types, méthodes, endpoints utilisés par les tâches suivantes.

- [ ] **Étape 1 : test qui échoue** — …
- [ ] **Étape 2 : lancer — ÉCHEC attendu**
- [ ] **Étape 3 : implémenter** — …
- [ ] **Étape 4 : lancer — SUCCÈS**
- [ ] **Étape 5 : vérification** — build vert, tests verts ; commit `type(portée): message`.

---

### Tâche N : vérification finale

- [ ] Suite backend complète : 0 échec.
- [ ] `ng build` : 0 erreur ; tests frontend verts.
- [ ] Migration appliquée en local, `has-pending-model-changes` = aucun changement.
- [ ] Parcours manuel : …
- [ ] Spec passée à `Implémentée`, docs génériques mises à jour si besoin, PR vers `develop`.
