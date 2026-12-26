# 2026-12-26 — Continuité des services : une étape de plan suit le déplacement de son CI

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : quand un CI change de périmètre (PER-07), les étapes des plans d'exercice qui le portent recopient son
  nouveau périmètre, comme les notifications et les propositions qui le visent (`RecordController.UpdateAsync`, bloc
  du déplacement). Le plan d'exécution, la feuille de conduite CSV et les entrées que S-Aloha inscrit ensuite au
  journal (SCM-13) nomment alors l'étape « un CI d'un autre périmètre » pour qui ne voit pas le nouveau périmètre
  (CAR-08). Les références de la continuité (SCM-12) et des périmètres (PER-07) le disent.
- **Pourquoi** : l'étape gardait le périmètre du CI relevé quand le plan s'était dressé ; un plan figé au démarrage ne
  se redresse plus, et le nom d'un CI parti dans un périmètre que le lecteur ne voit pas restait affiché. Les entrées
  du journal déjà inscrites restent telles quelles : le journal ne se modifie pas.
- **Vérifié** : test d'API
  `ContinuityExercisesTests.SCM_13_un_ci_deplace_apres_le_plan_n_est_plus_nomme_au_plan_ni_au_journal`, rouge avant
  la correction, vert après, avec ses témoins (le CI n'est plus lisible du membre ; l'application restée dans le site
  garde son nom) ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : déplacement d'un CI suivi par les étapes des plans d'exercice (SCM-12, PER-07).
