# 2026-11-30 — Navigation in spaces: rail, contextual panel, “Go to” palette

<sub>[← Archives](../readme.md)</sub>

- **What**: the sidebar becomes a rail of spaces 64 px wide (Steering, Practices,
  Projects, Compliance, Assistance, Settings) and a panel 216 px wide that shows the tree of
  the displayed space (NAV-01, NAV-02). Settings brings together My account, Configuration and
  Administration as subgroups; the Assistance space brings together the shortcuts of assisted triage,
  the Assisted CMDB and the MCP server (NAV-07). “Go to” palette (Ctrl K) with opening
  of a record by its reference (NAV-03), “+ New” through `?nouveau=1` (NAV-05), counters
  of the queues (NAV-04), pinned and recent items in the browser (NAV-06), account menu (NAV-08),
  mobile drawer by spaces (NAV-09). Labels: “IT service management”, “Continual
  improvement”, “Assessments”, “Compliance”; separate “Access tokens” page
  (`/preferences/tokens`); `#<clé>` anchor on each card of the optional features.
  Two routes: `GET /api/console/counters`, `GET /api/links/resolve`.
- **Why**: the maintainer's decision, in session, after an audit of the bar and three
  options mocked up ([ADR-0027](../../decisions/adr-0027-navigation-in-workspaces.md)): the
  bar of an Admin was about 1,180 px for 690 px visible at 1440 × 900, and the three
  featured capabilities were the least visible in the menu.
- **Proof**: `NavigationTests` (API: counters bounded to the managed perimeters and to the enabled Assisted
  CMDB, reference resolved within its perimeters and 404 elsewhere);
  `core/navigation.test.js`, `core/navMemory.test.js`, `Layout.test.jsx`,
  `Layout.rail.test.jsx`, `Layout.palette.test.jsx`, `Layout.perimeter.test.jsx`,
  `Layout.groups.test.jsx` and `Layout.sections.test.jsx` (rewritten for the spaces),
  `RecordList.nouveau.test.jsx`; complete Vitest suite and build of the interface green.
- **Files**: `backend/Core/Pilotage/ConsoleController.cs`,
  `backend/Core/Links/LinksController.cs`, `frontend/src/modules/registry.js`,
  `frontend/src/core/navigation.js`, `frontend/src/core/navMemory.js`,
  `frontend/src/core/useNavCounters.js`, `frontend/src/core/components/Layout.jsx`,
  `frontend/src/core/components/CommandPalette.jsx`, `frontend/src/styles.css`
- **Documentation**: `docs/reference/frontend.md` (Structure, Routes, Registry, Target
  navigation with the rules NAV-01 to NAV-09, Design), ADR-0027, `docs/reference/architecture.md`
  (routes), menu paths in `mcp-server.md`, `operations.md`, `nis2-compliance.md`,
  `imported-framework-assessments.md`, `product.md`, `action-plan.md`
- **Commit**: PR #446
