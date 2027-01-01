# 2027-01-01 — Saisies refusées : enfant d'un parent résolu, action sans titre ou sur un problème clos (INC-16, PRB-15)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le rattachement d'un incident refuse un parent Résolu comme un parent Clos (400 « Le parent est résolu ou
  clos : rattacher à un incident ouvert. ») ; une action corrective exige un titre, à la création comme à la
  modification qui le viderait ; un problème clos ne reçoit plus d'action (400).
- **Pourquoi** : la cascade d'INC-16 ne joue qu'à la résolution du parent, un enfant rattaché après elle ne serait
  jamais résolu par lui (décision du mainteneur du 2026-12-31, option A) ; `ActionsController` acceptait un titre vide
  et une création sur un problème Clos (#940).
- **Fichiers** : `IncidentsController.cs`, `ActionsController.cs`, `IncidentLot3Tests.cs`, `ProblemLifecycleTests.cs`,
  `AssistedDraftingTests.cs`.
- **Documentation** : cellules de statut d'INC-16 et de PRB-15.
- **Vérifié** : `INC_16_resoudre_le_parent_resout_ses_enfants_avec_la_meme_resolution` (rattachement à un parent résolu)
  et `PRB_15_une_action_a_un_titre_et_un_probleme_clos_n_en_recoit_plus`, rouges sur `main`, verts ensuite. Le test de
  RED-05 rattachait l'enfant à un majeur déjà résolu : le majeur est désormais résolu après les rattachements.
- **Commit** : correction de #940.
