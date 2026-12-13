# 2026-10-31 — Records: article review, sustainability, CI verification and attachments follow the role on the perimeter (PER-06)

<sub>[← Archives](../readme.md)</sub>

- **What**: a shared computation, `useManagerOn(perimeterId)` (role on the record's
  perimeter; directory role as the fallback as long as the list is not loaded), controls
  the life cycle of an article (review and archiving request KB-17, submission KB-21), the
  sustainability check of an improvement (CSI-15), the verification of a CI (CFG-15) and the removal of
  someone else's attachment (SOC-25; the record passes its perimeter to the tab). An interface
  test (directory User who manages the head office, and its control case, a directory Manager who is a
  mere user of the head office), which fails without the fix.
- **Why**: the API decides on `IsManager` of the record's perimeter
  (`RecordController`) or on `ManagerOn`; these blocks still compared the directory
  role, like the fields fixed for #208.
- **Files**: `frontend/src/core/useManagerOn.js`, `frontend/src/core/useManagerOn.test.jsx`,
  `frontend/src/core/components/Attachments.jsx`, `frontend/src/core/components/RecordDetail.jsx`,
  `frontend/src/modules/knowledge-management/pages/ArticleDetail.jsx`,
  `frontend/src/modules/continual-improvement/pages/ImprovementDetail.jsx`,
  `frontend/src/modules/service-configuration-management/pages/ConfigurationItemDetail.jsx`
  (`Verification` exported for the test)
- **Documentation**: CHANGELOG (§ Fixed)
- **Commit**: fix for #220
