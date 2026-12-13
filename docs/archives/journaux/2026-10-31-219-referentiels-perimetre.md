# 2026-10-31 — Reference data without a perimeter: the screens follow the role on the perimeters (PER-13)

<sub>[← Archives](../readme.md)</sub>

- **What**: a shared computation, `useManagesPerimeter` (Admin, or manager of at least one
  perimeter; directory role as the fallback as long as the list is not loaded), controls the
  buttons of the standard change models, freeze periods, the request catalogue and
  end-of-support dates, and the visibility of the Configuration section of the menu. The
  NIS 2 framework stays reserved for the Admin. An interface test (directory User who manages the
  head office, and its control case, a directory Manager who is a mere user), which fails without the fix.
- **Why**: since the fix for #202, the API decides on the “Manager” policy
  (manager of at least one perimeter, ADR-0014 D4); the screens still compared the directory
  role: buttons missing for whoever has the right, present for whoever receives 403.
- **Files**: `frontend/src/core/useManagesPerimeter.js`,
  `frontend/src/core/useManagesPerimeter.test.jsx`, `frontend/src/core/components/Layout.jsx`,
  `frontend/src/modules/change-enablement/pages/StandardChanges.jsx`,
  `frontend/src/modules/change-enablement/pages/ChangeSchedule.jsx`,
  `frontend/src/modules/service-request-management/pages/RequestCatalog.jsx`,
  `frontend/src/modules/service-configuration-management/pages/DiscoverySettings.jsx`
- **Documentation**: CHANGELOG (§ Fixed)
- **Commit**: fix for #219
