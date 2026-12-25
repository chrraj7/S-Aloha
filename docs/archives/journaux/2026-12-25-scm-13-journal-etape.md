# 2026-12-25 — Continuité des services : le journal d'une opération nomme l'étape comme le plan d'exécution

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les entrées que S-Aloha inscrit au journal d'une opération, « Étape lancée avant ses prérequis » (avec
  les prérequis restants) et « Étape en échec » (SCM-13), nomment l'étape par `ExerciseNotifications.StepName`, comme
  les notifications : une étape de CI d'un autre périmètre que celui de l'exercice y est nommée « un CI d'un autre
  périmètre », comme dans le plan d'exécution (CAR-08). La référence de la continuité le dit à la ligne de SCM-13.
- **Pourquoi** : le journal se lit de tous ceux qui voient le périmètre de l'exercice, et la rédaction assistée le
  reprend ; le plan d'exécution masque une étape de CI d'un autre périmètre, le journal doit faire de même. Les entrées
  déjà inscrites restent telles quelles : le journal ne se modifie pas.
- **Vérifié** : test d'API `ContinuityExercisesTests.SCM_13_le_journal_ne_nomme_pas_un_ci_d_un_autre_perimetre`, rouge
  avant la correction, vert après, avec son témoin (l'étape d'un CI du périmètre de l'exercice garde son nom) ;
  `python3 scripts/check-docs.py` sans erreur.
- **Commit** : entrées automatiques du journal d'une opération de continuité (SCM-13).
