# 2026-12-24 — Continuité des services : la notification « Étape confiée » nomme l'étape comme le plan d'exécution

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la notification « Étape confiée » (SCM-23) nomme l'étape par
  `ExerciseNotifications.StepName`, comme la notification « Étape en échec » : une étape de CI d'un autre
  périmètre que celui de l'exercice y est nommée « un CI d'un autre périmètre », comme dans le plan d'exécution
  (CAR-08). La référence de la continuité le dit à la ligne de SCM-23.
- **Pourquoi** : le titre d'une étape de CI porte la référence et le nom du CI ; le plan d'exécution le masque à qui
  ne voit pas son périmètre, la notification doit faire de même.
- **Vérifié** : test d'API
  `ContinuityExercisesTests.SCM_23_l_etape_confiee_ne_nomme_pas_un_ci_d_un_autre_perimetre`, rouge avant la
  correction, vert après, avec son témoin (l'étape d'un CI du périmètre de l'exercice garde son nom) ;
  `ContinuityExercisesTests` et `ExerciseDraftingTests` verts ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : notification « Étape confiée » de la continuité des services (SCM-23).
