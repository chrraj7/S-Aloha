# 2026-11-18 — PER-08: the evidence of a NIS 2 assessment masks the target in another perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: the evidence of an answer (`GET /api/assessments/{id}/questionnaire` and
  `/export`) follows PER-08. The copy taken when it was added (type, identifier, reference, title)
  is served only if the reader sees the target in their **current** perimeter. Otherwise, the evidence
  still counts (`hidden`, without type, identifier or reference, title “Record in another
  perimeter”), the export writes this label, and `DELETE …/evidence/{id}` answers 404, as
  for a masked link. The questionnaire shows it without a link or a “Remove” button. A
  deleted target keeps its copy, as before.
- **Why**: adding checked the right of **the author**, but the copy was never
  read again against the reader's perimeter, nor against that of the target when it is moved
  (PER-07).
- **Checked**: `PerimeterViewsTests.PER_08_NIS_08_une_preuve_d_un_autre_perimetre_est_masquee_au_questionnaire_et_a_l_export`.
  It covers a target of another perimeter and a target moved afterwards. The control case is the
  head office's evidence, always described. The Admin and a user of both perimeters read everything,
  and the latter removes their evidence. The test is red without the fix. The interface test
  `Assessment.test.jsx` checks that masked evidence is shown without a link or a button.
- **Files**: `backend/Modules/ComplianceAssessment/Controllers/AssessmentsController.cs`,
  `frontend/src/modules/compliance-assessment/components/Questionnaire.jsx`,
  `frontend/src/modules/compliance-assessment/components/Assessment.test.jsx`,
  `tests/SAloha.Api.Tests/PerimeterViewsTests.cs`
- **Documentation**: NIS 2 compliance (NIS-08, route of the evidence), perimeters (PER-08)
- **Commit**: PER-08, evidence of a NIS 2 assessment
