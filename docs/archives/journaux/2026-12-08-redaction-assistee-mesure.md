# 2026-12-08 — Assisted drafting, measurement and test set (F17, step 4)

<sub>[← Archives](../readme.md)</sub>

- **What**:
  - **Measurement** (RED-11): `GET /api/admin/assisted-drafting/metrics` (Admin). Per task, over 30 and 90 days:
    - decisions on drafts;
    - share of the text modified in corrected drafts: edit distance on words, related to the longer of the two texts (2,000 words compared at most);
    - drafts discarded by form and by facts (reports of the container);
    - requests finished and failed, average and longest duration;
    - for articles, the share published within 30 days: first published version (KB-15) of the created article, whose identifier is now kept in the retained value of the draft.
  - **Managers' reporting** (REP-70): an “Assisted drafting” part (decisions per task, managed perimeters, CSV export), and the tab also opens when only assisted drafting is enabled.
  - **Usual duration**: `GET /api/assisted-drafting/settings` also returns the median of the requests finished over 30 days, shown during preparation.
  - **Interface**: the measurement in `AssistedDraftingSettings`, a task mostly rejected flagged.
  - **Test set** (RED-12): `demo/donnees/redaction-assistee.json`, 30 resolved incidents (including host names, addresses, serial numbers and emails, for pseudonymisation and RED-08) and 6 major incidents with their problem, their timeline in UTC, their children and their comments. Each record carries its expected facts.
  - **Calibration**: `DraftingCalibrationTests` always checks the set; on demand (`RED_CALIBRATION_URL`), it runs the measurement on a real model and writes a report with 10 drafts to rate.
- **Why**: fourth step of workstream F17 ([ADR-0030](../../decisions/adr-0030-assisted-drafting.md)).
- **Left**: the measurement on a model inside the IT estate (the AMD, at the maintainer's request), then the default values (a task below 70 % switched off); RED-12 stays 🔜 until then.
- **Trials**:
  - `AssistedDraftingTests` (API): measurement (corrected with modified share, published within 30 days, fact discarded, request finished, review rejected, publication null for a review), refused to the manager, the manager's reporting, usual duration;
  - `AssistedDraft.test.jsx`: usual duration, measurement in the settings;
  - `Reporting.test.jsx`: tab opened by assisted drafting alone;
  - `DraftingCalibrationTests`: set of 30 and 6 records, facts present in the sources;
  - suites of the container (80), of the API and of the interface (443), build of the interface.
- **Files**:
  - API: `backend/Core/Features/AssistedDraftingMetrics.cs`, `AssistedDrafting.cs`, `backend/Core/Pilotage/DashboardController.cs`, `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs`;
  - interface: `frontend/src/core/pages/admin/AssistedDraftingSettings.jsx`, `frontend/src/core/pages/reporting/AssistedTab.jsx`, `frontend/src/core/pages/Reporting.jsx`, `frontend/src/core/components/AssistedDraft.jsx`, `frontend/src/api.js`;
  - test set: `demo/donnees/redaction-assistee.json`;
  - their tests.
- **Documentation**: `docs/reference/assisted-drafting.md` (RED-11 ✅, RED-12 prepared), `docs/reference/reporting.md` (REP-70), `docs/reference/practices/readme.md` (485 ✅, 1 🔜), `docs/action-plan.md`, `README.md`, `docs/readme.md`, changelog note
- **Commit**: F17 step 4
