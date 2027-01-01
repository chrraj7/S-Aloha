# 2027-01-01 — Conformité NIS 2 : un écart à l'action abandonnée dit comment la relancer (#931, NIS-15)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `AssessmentsController.CreateImprovement` garde « une seule action par exigence », mais son 409 dit, pour
  une action Abandonnée, « Cet écart est traité par AMI-…, abandonnée : la reproposer depuis sa fiche. » ; la synthèse
  (`Synthesis.jsx`, colonne Action) ajoute sous une action abandonnée « À reproposer depuis sa fiche pour traiter
  l'écart. ».
- **Pourquoi** : décision du mainteneur du 2026-12-31 sur #931 (option B) : une action par écart, son motif d'abandon
  reste lisible sur la même fiche ; relancer demande une nouvelle validation de gestionnaire (CSI-12). Le 409
  « déjà traité » ne disait pas que l'action était abandonnée, ni comment en sortir.
- **Fichiers** : `backend/Modules/ComplianceAssessment/Controllers/AssessmentsController.cs`,
  `frontend/src/modules/compliance-assessment/components/Synthesis.jsx`,
  `tests/Tafarina.Api.Tests/ComplianceAssessmentTests.cs`,
  `frontend/src/modules/compliance-assessment/components/Assessment.test.jsx`.
- **Documentation** : NIS-15 (`docs/reference/processus/conformite-nis2.md`, cellule de statut ; énoncé inchangé).
- **Vérifié** : `ComplianceAssessmentTests.NIS_15_une_action_abandonnee_se_repropose_depuis_sa_fiche` (action créée
  puis abandonnée avec motif ; 409 au message de relance ; synthèse : action et statut « Abandonnée ») et le test
  Vitest « NIS-15 : l'écart garde son action abandonnée » échouent sur `main` et passent avec la correction.
- **Commit** : correction de #931.
