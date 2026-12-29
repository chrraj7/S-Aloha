# 2026-12-29 — Continuité : les suites en retard d'un autre périmètre comptées sans être nommées (SCM-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : au poste de pilotage de la capacité de reconstruction (`GET /api/continuity/capacity`, `findings`), une
  suite en retard dont l'amélioration est dans un périmètre que le lecteur ne voit pas compte toujours dans `late`, comme
  aux indicateurs (SCM-33) et à la preuve NIS 2 (SCM-24), mais sa ligne ne porte ni identifiant, ni référence, ni titre,
  ni échéance : `hidden`, et le titre « Amélioration d'un autre périmètre ». La page l'écrit sans lien. Le constat garde
  une copie de sa cible, qui ne suit pas un déplacement de l'amélioration : le périmètre se relit donc à chaque lecture,
  comme pour les étapes d'un plan d'exécution (« CI d'un autre périmètre ») et les liens (PER-08).
- **Pourquoi** : une liste entre périmètres ne nomme pas un enregistrement que le lecteur ne voit pas (PER-07, PER-08).
- **Fichiers** : `ContinuityCapacityController.cs`, `ReconstructionCapacity.jsx`, leurs tests.
- **Documentation** : la route du poste de pilotage dans la référence de la pratique.
- **Vérifié** : test d'API
  `ContinuityExercisesTests.SCM_30_une_suite_en_retard_d_un_perimetre_qu_on_ne_voit_pas_est_comptee_sans_etre_nommee`
  (témoin : nommée tant qu'elle est dans le périmètre lu ; passée dans un autre, sa fiche refusée au gestionnaire, 404 ;
  le poste de pilotage la compte, sans titre, identifiant, référence ni échéance ; l'Admin la lit nommée), rouge sur `main`
  (le titre figure dans la réponse), vert avec le changement ; un test d'interface dans `ReconstructionCapacity.test.jsx`
  (une ligne sans lien ni échéance), rouge sans le changement de la page.
- **Commit** : suites en retard d'un autre périmètre comptées sans être nommées au poste de pilotage (SCM-30).
