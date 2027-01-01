# 2027-01-01 — Revues périodiques : une échéance passée se recalcule à la validation et à la publication (#930)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : à la validation d'une évaluation (`AssessmentsController.OnStatusChanged`), une prochaine évaluation
  absente **ou antérieure au jour de la validation** repart à validation + 12 mois (NIS-16) ; à la publication d'un
  article (`KnowledgeController.OnStatusChanged`), une date de revue absente **ou passée** repart à publication +
  12 mois (KB-11). Une date future choisie à la main reste gardée dans les deux cas.
- **Pourquoi** : décision du mainteneur du 2026-12-31 sur #930 (option A). Les deux échéances étaient posées par
  `??=` : une date passée était gardée et relançait aussitôt après une revalidation ou une republication.
- **Fichiers** : `backend/Modules/ComplianceAssessment/Controllers/AssessmentsController.cs`,
  `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs`, `tests/Tafarina.Api.Tests/KnowledgeTests.cs`,
  `tests/Tafarina.Api.Tests/ComplianceExitMvpTests.cs`.
- **Documentation** : énoncés de KB-11 et NIS-16 complétés comme la décision les écrit
  (`docs/reference/processus/gestion-des-connaissances.md`, `conformite-nis2.md`), avec les champs `ReviewDate` et
  `NextAssessmentDate` du modèle de données.
- **Vérifié** : `KnowledgeTests.KB_11_une_revue_passee_se_recalcule_a_la_publication` et
  `ComplianceExitMvpTests.NIS_16_une_echeance_passee_se_recalcule_a_la_revalidation` échouent sur `main` (échéance
  gardée au mois passé) et passent avec la correction.
- **Reste** : le troisième point de #930, KB-03 (un article publié ne se vide pas de sa date de revue, 400), dans une
  PR à part : la garde demande d'adapter quatre fichiers de tests dont le `PUT` d'un article publié omet la date.
- **Commit** : correction de #930 (partie 1).
