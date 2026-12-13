# 2026-11-17 — PER-08: the NIS 2 summary and the degraded service mask the target in another perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: the improvement action linked to a gap (`GET /api/assessments/{id}/score` and
  `/export`, 409 refusal of `POST /api/assessments/{id}/improvements`) and the CI at fault in a
  degraded service (`GET /api/services/{id}/degradation`) follow PER-08: a target in a
  perimeter the caller cannot see counts (gap handled, service degraded) without being
  described (`hidden`, without an identifier or a reference). The summary shows “Action in another
  perimeter” instead of the link and the create button; the “Degraded service” banner
  cites “CI in another perimeter” without a link.
- **Why**: PER-08 requires that a link does not describe the record of another
  perimeter; these two readings go through links and must mask like the list of
  links, the impact of a CI and the conflicts of changes.
- **Files**: `backend/Modules/ComplianceAssessment/Controllers/AssessmentsController.cs`,
  `backend/Modules/ServiceLevelManagement/Controllers/ServicesController.cs`,
  `frontend/src/modules/compliance-assessment/components/Synthesis.jsx`,
  `frontend/src/modules/service-level-management/pages/ServiceDetail.jsx`,
  `tests/SAloha.Api.Tests/PerimeterViewsTests.cs`
- **Documentation**: perimeters (PER-08), NIS 2 compliance (NIS-15, route of the summary)
- **Commit**: PER-08, NIS 2 summary and degraded service
