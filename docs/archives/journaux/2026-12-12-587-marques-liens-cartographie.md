# 2026-12-12 — Cartographie : deux tableaux de liens disaient encore 🔜

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les liens « CI → Cartographie » (gestion de la configuration) et « Service → Cartographie » (gestion des
  niveaux de service) passent à ✅. Les 21 règles CAR sont faites depuis le 2026-12-09, et ces liens existent : carte
  et reconstruction d'un service (`GET /api/services/{id}/map`, `GET /api/services/{id}/reconstruction`,
  `backend/Modules/ServiceLevelManagement/Controllers/ServicesController.cs`), carte d'un CI, onglets « Cartographie » et
  « Reconstruction ». Le lien « Découverte → Amélioration continue » reste 🔜 : il n'est pas fait.
- **Pourquoi** : une marque 🔜 fausse fait croire qu'une fonction manque. La synthèse des règles ne compte pas ces
  tableaux de liens : elle était juste et ne change pas.
- **Test** : aucun, la documentation seule change ; preuves citées ci-dessus.
- **Documentation** : `docs/reference/processus/gestion-de-la-configuration.md`,
  `docs/reference/processus/gestion-des-niveaux-de-service.md`.
- **Commit** : #587, marques des liens de la cartographie
