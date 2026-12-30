# 2026-12-30 — CMDB : la fiche d'un CI masque la relation vers un CI d'un autre périmètre (PER-08)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/configuration-items/{id}` rend une relation (sortante ou entrante) vers un CI que l'utilisateur ne
  voit pas avec l'identifiant 0 et le seul titre « CI d'un autre périmètre », sans référence, type ni statut ; l'Admin
  lit les deux extrémités. `DELETE /api/configuration-items/relations/{id}` répond 404 pour une relation masquée.
  L'onglet « Relations et impact » de la fiche la cite sans lien ni bouton de retrait.
- **Pourquoi** : PER-08 — un lien ne donne pas accès à l'enregistrement d'un autre périmètre ; la carte (CAR-08) et
  l'impact masquaient déjà ce CI, la fiche le décrivait encore.
- **Fichiers** : `ConfigurationItemsController.cs` (vue de la fiche, retrait), `Views.cs` (CI masqué),
  `PerimeterAccess.cs` (portée déjà chargée de la requête), `ConfigurationItemDetail.jsx`, les deux tests.
- **Documentation** : PER-08 dans `perimetres.md`.
- **Vérifié** : `PerimeterViewsTests.PER_08_la_fiche_d_un_CI_masque_la_relation_vers_un_CI_d_un_autre_perimetre` (un CI
  du Siège relié à un CI du Siège, témoin, à un CI de l'Usine, et dépendant d'un CI de l'Usine ; un User du Siège :
  404 sur le CI de l'Usine, ses relations masquées dans la fiche, retrait refusé ; l'Admin lit tout) et
  `ConfigurationItemDetail.per08.test.jsx` (ni lien ni bouton sur la ligne masquée, témoin intact), rouges sur `main`,
  verts avec le changement.
- **Commit** : relations d'un CI vers un autre périmètre masquées dans sa fiche (PER-08).
