# 2026-12-30 — Catalogue des services : la fiche ne cite que les SLA des périmètres de l'utilisateur (PER-05)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/services/{id}` rend, dans `agreements`, les seuls accords de service (SLA) des périmètres de
  l'utilisateur ; l'Admin les lit tous. Le service lui-même reste visible de toute l'organisation.
- **Pourquoi** : PER-05 partage le catalogue des services, pas les accords, qui sont des enregistrements de leur
  périmètre : un SLA hors des périmètres de l'utilisateur répond 404 en direct, sa fiche de service le cite désormais de
  même.
- **Fichiers** : `ServicesController.cs` (vue de la fiche), `PerimeterAccess.cs` (portée déjà chargée de la requête),
  le test.
- **Documentation** : PER-05 dans `perimetres.md`.
- **Vérifié** : `PerimeterViewsTests.PER_05_la_fiche_d_un_service_partage_ne_cite_que_les_SLA_des_perimetres_de_l_utilisateur`
  (un SLA au Siège, un à l'Usine, un User du Siège : 404 sur le SLA de l'Usine, la fiche du service ne cite que celui du
  Siège, l'Admin lit les deux), rouge sur `main`, vert avec le changement.
- **Commit** : fiche d'un service limitée aux SLA visibles (PER-05).
