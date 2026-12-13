# 2026-11-16 — Weekly documentation maintenance

- **What**: check of zone 3 (frontend and routes against `frontend/src`, week 3 of the month); the frontend reference finds again the routes and modules actually declared.
- **Why**: `docs/reference/frontend.md` omitted four routes of `frontend/src/App.jsx` (`/changes/models`, `/regulatory-notifications`, `/regulatory-notifications/:id`, `/admin/search`) and, in the tree, the modules `compliance-assessment` and `regulatory-notifications` as well as several pages of the base and of Configuration.
- **Files**: `docs/reference/frontend.md` (§ Structure, § Routes).
- **Documentation**: `docs/reference/frontend.md`. Evidence: `frontend/src/App.jsx:73-128` (routes), `frontend/src/modules/registry.js:63,108,141` (navigation entries), tree of `frontend/src/modules/` and `frontend/src/core/pages/`.
- **Commit**: documentation maintenance of 2026-11-16 (zone 3)

## Action plan realigned

Issues cited by `docs/action-plan.md`: #2, #4, #8, #9, #31, #42, #172 (PRs merged or closed in October 2026), #120 (closed on 2026-10-26), #121 (closed on 2026-11-03), #122 (closed on 2026-11-03), #123 (closed on 2026-11-03), #124 (closed on 2026-10-23), #125 (closed on 2026-11-03), #126 (open). No passage to fix: the plan already presents #126 as open and #120 to #125 as done. No workstream to settle.

## Discrepancy reported, not fixed

- `docs/reference/frontend.md` § Configuration (row `/changes/models`) reserves the standard change models for Manager and Admin; the registry (`registry.js:63`) shows the entry to everyone and `StandardChanges.jsx` tests no role on the interface side (the API remains the judge). To decide: document “management reserved” or hide the entry.
