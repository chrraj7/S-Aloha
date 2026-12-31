# 2026-12-31 — Nettoyage des doublons : les enfants d'un incident fusionné suivent l'incident conservé (ADM-41)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : à la fusion d'un incident dans un autre (`POST /api/admin/duplicates/merge`), ses incidents enfants sont
  rattachés à l'incident conservé, chaque rattachement tracé au journal d'audit de l'enfant (champ « incident parent »,
  par les références) ; le résultat compte `childrenMoved`, que la page des doublons annonce. Si l'incident conservé
  était l'enfant du doublon, il n'a plus de parent et devient celui des autres enfants. La fusion est refusée (400, à
  traiter à la main) si l'incident conservé est clos ou rattaché à un autre parent : mêmes contrôles qu'au rattachement.
- **Pourquoi** : la suppression du doublon détachait ses enfants sans message (clé étrangère `SetNull`) ; la résolution
  de l'incident conservé ne les atteignait plus (#936).
- **Fichiers** : `backend/Core/Administration/Duplicates.cs`, `AdminController.cs`,
  `frontend/src/core/pages/admin/Duplicates.jsx`, `AdminDuplicatesTests.cs`, `Duplicates.test.jsx`.
- **Documentation** : ADM-41 (cellule de statut).
- **Vérifié** : `ADM_41_les_enfants_du_doublon_suivent_l_incident_conserve` (enfant rattaché et tracé ; incident
  conservé enfant du doublon ; refus si l'incident conservé est enfant d'un autre ou clos, rien de supprimé) rouge sur
  `main`, vert ensuite ; `Duplicates.test.jsx` annonce les enfants rattachés.
- **Commit** : correction de #936.
