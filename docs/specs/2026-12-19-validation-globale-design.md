# Design — Validation globale

Date : 2026-12-19
Statut : Implémentée — demandée par le propriétaire le 2026-12-19 (« il faut un bouton qui permet à l'admin de valider automatiquement tous les éléments non validés »)

## Besoin

L'IA ajoute le contenu par lots de plusieurs dizaines d'éléments. Les valider page par page est trop long : l'administrateur veut valider d'un geste tout ce qui attend.

## Décisions

| # | Décision |
| --- | --- |
| VG1 | Un bouton **« Tout valider (N) »** dans l'écran « À valider », vue « À vérifier ». N est le nombre de contenus à vérifier qui répondent aux filtres affichés (nature, thème, niveau, type), toutes pages confondues. Sans filtre, il valide toute la file. |
| VG2 | Une confirmation rappelle le nombre et que le contenu devient visible par les apprenants. Un message annonce ensuite le nombre de contenus validés. |
| VG3 | Route `POST /api/admin/review/validate-all?kind=&theme_id=&level=&type=` (administrateur seulement), même règle de filtre que la liste : un filtre de type d'élément ne garde que les éléments. Le motif de rejet éventuel est effacé. |
| VG4 | Une seule écriture : si un contenu est modifié entre-temps (écriture concurrente), rien n'est validé et l'écran affiche l'erreur ; il suffit de recommencer. Chaque contenu validé est inscrit au journal et peut être annulé. |
| VG5 | L'IA ne peut toujours pas valider elle-même : la route est réservée aux administrateurs. |
