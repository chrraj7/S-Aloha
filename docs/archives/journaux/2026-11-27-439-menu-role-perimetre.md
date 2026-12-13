# 2026-11-27 — Configuration menu: staging area and Assisted CMDB according to the role per perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: the sub-entries “Staging area” and “Assisted CMDB” of the Configuration module
  follow the manager role on a perimeter (`useManagesPerimeter`), like the
  Configuration section, and no longer the AD role.
- **Why**: the API serves these screens to the managers of a perimeter (ADR-0014 D4, PER-03).
  An AD User account that manages a perimeter did not see them in the menu; an
  AD Manager account that is a mere user of its perimeters saw them and received 403.
- **Proof**: `Layout.perimeter.test.jsx` (real registry, `perimeters.mine` simulated) fails on
  `main` for both cases of the defect and passes after the fix; control cases Manager everywhere, AD
  Admin and User everywhere; complete Vitest suite green.
- **Files**: `frontend/src/core/components/Layout.jsx`,
  `frontend/src/core/components/Layout.perimeter.test.jsx`
- **Documentation**: `docs/reference/frontend.md` (§ Registry, `roles`)
- **Commit**: fix for #439
