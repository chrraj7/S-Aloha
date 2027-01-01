# 2027-01-01 — Changements : le résultat attend la mise en œuvre ; un échec après la clôture exige la revue (CHG-04, CHG-15)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le résultat (Réussi ou Échoué) n'est admis que sur un changement Mis en œuvre ou Clos (400 avant) ; un
  changement clos dont le résultat passe « Échoué » exige la revue post-implémentation (400 sans elle).
- **Pourquoi** : le résultat n'était contrôlé qu'à l'entrée d'un statut. Posé « Échoué » par un utilisateur sur un
  changement standard encore Autorisé, il suspendait le modèle pour tous (CHG-27) ; passé « Échoué » sur un changement
  clos « Réussi », il échappait à la revue de CHG-15 (#935).
- **Fichiers** : `ChangesController.cs`, `ChangeLifecycleTests.cs`, `ProblemChangeLot3Tests.cs`.
- **Documentation** : cellules de statut de CHG-04 et CHG-15.
- **Vérifié** : `CHG_04_CHG_15_le_resultat_attend_la_mise_en_oeuvre_et_un_echec_apres_cloture_exige_la_revue`, rouge sur
  `main` (200 pour un résultat posé sur un changement Autorisé), vert ensuite. Le test de CHG-27 posait l'échec sur un
  changement Autorisé : il conduit désormais le changement jusqu'à Mis en œuvre avant, vert sur `main` comme sur la branche.
- **Commit** : correction de #935.
