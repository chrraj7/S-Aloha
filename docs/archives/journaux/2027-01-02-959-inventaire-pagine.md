# 2027-01-02 — Inventaire : lu colonne par colonne et par pages, liste par liste (#959, partie 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/configuration-items/inventory` ne lit plus que les colonnes du rapport (projection) ; `q` et
  `only` y filtrent les listes comme le faisait la page ; `list` (`applications` ou `hardware`) avec `page` et `size`
  (ou `pageSize`, 25 par défaut, 200 au plus) rend une page de cette liste, son total dans `X-Total-Count`, et `null`
  pour l'autre. Le résumé compte toujours tout le parc visible. Sans `page`, les listes filtrées restent entières. La
  page « Inventaire » lit 50 lignes par page (`Pager`) ; un filtre, un onglet ou « Inclure les retirés » changé repart
  de la première page ; « Exporter » demande la liste filtrée entière, sans page ; « Imprimer » imprime la page
  affichée, son étendue (« 1–50 sur … ») comprise.
- **Pourquoi** : #959 — l'inventaire des actifs matériels rendait 8,5 Mo, 17 459 lignes et 250 403 éléments à l'écran
  sur le volume d'une organisation moyenne. Partie 2 de l'option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/959#issuecomment-8306928738).
  Appelants relus : la page « Inventaire » seule lit cette route ; ni le client mobile, ni les outils MCP ne
  l'appellent, et l'export passe par la liste entière.
- **Fichiers** : `ConfigurationItemsController.cs`, `api.js`, `Inventory.jsx`, `Inventory.f15.test.jsx`,
  `CmdbInventoryTests.cs`, `gestion-de-la-configuration.md`, `frontend.md`.
- **Vérifié** : `CmdbInventoryTests.Issue_959_l_inventaire_se_lit_par_pages_liste_par_liste_resume_inchange` rouge sur
  `main` 9b12651, vert sur la branche ; `Inventory.f15.test.jsx` (pages demandées à l'API, export sans page) ; suite
  d'API et suite Vitest entières.
- **Commit** : correction de #959, partie 2.
