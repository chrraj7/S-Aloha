# 2026-11-13 — PRJ-07: the end of a stage can no longer be validated on a closed or abandoned project (#303)

<sub>[← Archives](../readme.md)</sub>

- **What**: `POST /api/projects/{id}/phases/{stage}/approve` goes through the common guard of the
  project's registers (`ProjectPartController.Load`, for writing): 400 “… it can no longer be
  modified” on a Closed or Abandoned project, 400 “Component not enabled” on a project without
  phases or stages, then the project manager's right as before. The screen no longer offers
  “Validate the end of the stage” on a frozen project.
- **Why**: the action route loaded the project without this guard; a project manager
  finished a stage and opened the next on a finished project (review of 2026-11-12).
- **Checked**: `ProjectManagementTests.PRJ_07_la_fin_d_etape_ne_se_valide_plus_sur_un_projet_fige`
  (Closed, Abandoned; project manager and manager; stages unchanged),
  `PRJ_03_la_fin_d_etape_ne_se_valide_pas_sans_le_composant`, and on the interface side
  `Project.test.jsx` (“Management stages”); all red without the fix.
  `Prince2_business_case_etapes_et_registres` remains the control case of the allowed case.
- **Left**: the backlog's rank arrows stay displayed on a frozen project (the API already
  refuses them); the “Burndown” button, read-only, must stay.
- **Files**: `backend/Modules/ProjectManagement/Controllers/ProjectPartController.cs`,
  `ProjectPartsControllers.cs`, `frontend/src/modules/project-management/components/Registers.jsx`,
  `Project.test.jsx`, `tests/SAloha.Api.Tests/ProjectManagementTests.cs`
- **Documentation**: project management specification (PRJ-07, § 9)
- **Commit**: fix for #303
