# 2027-01-02 — Changements : la revue post-implémentation d'un changement clos ne s'efface plus (CHG-15, #1019)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `ChangesController.CheckStatusAsync` refuse (400, même message qu'à la clôture) l'envoi qui vide la revue
  post-implémentation d'un changement Clos, Urgent ou de résultat « Échoué ». La revue se corrige toujours ; un
  changement clos sans revue avant la règle reste modifiable, seul l'effacement d'une revue existante étant refusé ; un
  résultat corrigé en « Réussi » sur un changement Normal ou Standard lève l'exigence, comme à la clôture.
- **Pourquoi** : #1019, option A de la décision du mainteneur du 2027-01-02 (énoncé de CHG-15 complété) — la revue,
  exigée à la clôture pour garder les causes et les enseignements, s'effaçait à l'envoi suivant.
- **Vérifié** : `ChangeLifecycleTests.CHG_15_la_revue_d_un_changement_clos_urgent_ou_echoue_ne_s_efface_plus`, rouge sur
  `main` (200 au lieu de 400), vert sur la branche.
- **Commit** : correction de #1019.
