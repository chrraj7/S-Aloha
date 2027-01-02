# 2027-01-02 — Actions correctives : le suivi transverse se lit par pages (#959, partie 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/actions` accepte `page` et `size` (ou `pageSize`, 25 par défaut, 200 au plus) et rend une page,
  le total dans l'en-tête `X-Total-Count`, comme le socle commun ; l'ordre (échéance, puis identifiant) ne reprend ni
  ne saute aucune ligne d'une page à l'autre. Sans `page`, la liste reste entière et porte le même total : aucun
  appelant d'avant ne perd de ligne en silence. La page « Actions correctives » lit 50 actions par page (`Pager`) ;
  un filtre changé repart de la première page.
- **Pourquoi** : #959 — le suivi rendait 1,6 Mo et 6 256 lignes sur le volume d'une organisation moyenne. Partie 1 de
  l'option A de la [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/959#issuecomment-8306928738)
  (l'inventaire et l'impact d'un CI suivent, une PR chacun). Appelants relus : la page « Actions correctives » seule
  lit cette route ; ni le client mobile, ni les outils MCP, ni un export ne l'appellent.
- **Fichiers** : `ActionsController.cs`, `api.js` (`actions.page`, qui remplace `actions.all`), `Actions.jsx`,
  `Actions.test.jsx`, `ProblemLifecycleTests.cs`, `gestion-des-problemes.md`, `architecture.md`, `frontend.md`.
- **Vérifié** : `ProblemLifecycleTests.Issue_959_le_suivi_des_actions_se_lit_par_pages_avec_son_total` rouge sur
  `main` 9b12651, vert sur la branche ; `Actions.test.jsx` (page, total, retour à la première page) ; suite d'API :
  762 verts et les 10 échecs SSH et SNMP connus de l'environnement ; suite Vitest entière verte.
- **Commit** : correction de #959, partie 1.
