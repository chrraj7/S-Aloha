# 2026-11-24 — Settings and measurement of the Assisted CMDB (F14 step 5d, CMA-10, CMA-12)

<sub>[← Archives](../readme.md)</sub>

- **What**: the Admin's settings and the measurement, on the model of assisted triage (TRI-10, TRI-13).
  - **Settings** (CMA-12): `{ tasks, maxItems, pairsPerRequest, stagingHelp }` in the column
    `OptionalFeatures.SettingsJson` (without a migration); by default all tasks, 500 CIs,
    50 pairs, help with the staging area enabled; bounds: from 20 to 500 CIs, from 10 to 50 pairs.
    `/api/admin/features/{key}/settings` now serves both features that have
    settings (`IFeatureSettings`: bounds and recorded fields), each changed setting recorded in the log.
  - **Effects**: a withdrawn task can no longer be launched (400) and the container no longer processes it,
    even if launched before; `AssistedCmdb:MaxItems` stays the operations ceiling, the Admin's limit
    applies below it; Merge goes by requests of the set size; with help with the staging area
    switched off, the staging area's internal route no longer hands over any asset and the option of the discovery task
    is hidden. Managers read `GET /api/assisted-cmdb/settings`.
  - **Measurement** (CMA-10): `GET /api/admin/assisted-cmdb/metrics`, per task (the six, and the help
    with the staging area), over 30 and 90 days: shares accepted, corrected, rejected, expired (the open ones
    pending, outside the shares); non-compliant responses according to the traces (OPT-27: discarded
    responses, plus one compliant per valid call), failed calls, average duration of calls;
    analyses finished, average and maximum duration, and failed.
  - **Interface**: Assisted CMDB card in Administration › Optional
    features (settings, measurement, task mostly rejected flagged); Configuration › Assisted
    CMDB offers only the tasks proposed and shows the set limit.
- **Why**: 5d of step 5 of workstream F14 (#367); CMA-10 and CMA-12 ✅. CMA-11 remains
  (test set measured on a model that runs inside the IT estate), which will set the tasks switched off by
  default, then featuring the Assisted CMDB. The table of rule counts
  (practices) is updated for steps 4 to 6 (OPT, CMA, MCP).
- **Proof**: `AssistedCmdbSettingsTests` (defaults, recorded modification, bounds, read by
  managers and by the container, withdrawn task refused, set limit, help with the staging area switched off),
  `AssistedCmdbMetricsTests` (shares per task over 30 and 90 days, non-compliant responses,
  duration of analyses, 403, 404 when off), `FeatureSettingsTests`, the container's `AssistedCmdbSettingsTests`
  (withdrawn task skipped, pairs per request), `AssistedCmdbSettings.test.jsx`,
  `AssistedCmdb.test.jsx`, `DiscoverySettings.test.jsx`.
- **Files**: `backend/Core/Features/FeatureSettings.cs`,
  `backend/Modules/ServiceConfigurationManagement/{AssistedCmdb,AssistedCmdbMetrics,AssistedStaging}.cs`,
  `features/SAloha.Features/AssistedCmdb/{AssistedCmdb,Duplicates}.cs`,
  `features/SAloha.Features/Host/ApiClient.cs`, `frontend/src/api.js`,
  `frontend/src/core/pages/admin/{AssistedCmdbSettings,OptionalFeatures}.jsx`,
  `frontend/src/modules/service-configuration-management/pages/{AssistedCmdb,DiscoverySettings}.jsx`
- **Documentation**: Assisted CMDB (§ 2 to § 5; CMA-10, CMA-12 ✅), optional
  features (§ 5, § 6, OPT-13), operations, interface, practices (counts), action plan,
  release note
- **Commit**: #367
