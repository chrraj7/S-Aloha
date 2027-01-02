# 2027-01-02 — Connaissances : KB-11 ne recalcule la date de revue qu'au passage au statut Publié (#1011)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'énoncé de KB-11 précise « au passage au statut Publié » ; sa cellule de statut et la ligne `ReviewDate`
  du modèle de données disent que la republication par la retouche d'un gestionnaire (KB-03, KB-15) ne recalcule pas
  une date de revue passée : l'article reste dans les revues échues jusqu'à la confirmation de revue (KB-17) ou une date
  saisie. Le comportement ne change pas : c'est celui que le code tient déjà (`KnowledgeController.OnStatusChanged`).
- **Pourquoi** : #1011, option B de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/1011#issuecomment-8306927466) —
  aucun énoncé ne disait si la republication par retouche était une « publication » au sens de KB-11.
- **Fichiers** : `gestion-des-connaissances.md`, `KnowledgeTests.cs`.
- **Vérifié** : `KnowledgeTests.KB_11_la_republication_par_retouche_garde_une_revue_passee` — article publié (date
  portée à un an), date remise au mois passé, puis contenu retouché : version 2, toujours Publié, date de revue
  inchangée. Vert sur `main` et sur la branche : le test tient la règle écrite, sans changement de code.
- **Commit** : correction de #1011.
