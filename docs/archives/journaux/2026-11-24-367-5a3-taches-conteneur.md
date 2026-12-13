# 2026-11-24 — Assisted CMDB in the container: Rename, Normalise, Reclassify (F14 step 5a-3, CMA-02, CMA-07, CMA-09)

<sub>[← Archives](../readme.md)</sub>

- **What**: the execution of an analysis in the `features` container.
  - **Analysis** (CMA-01): announced by the feed (`analysis.requested`), processed only when queued;
    Running, then one report per batch, then Done, or Failed with the reason when the
    model is down or too slow (OPT-28). Replayed after a restart, a finished analysis
    is not redone.
  - **Batches**: the CIs of the selection, or of the perimeter page after page, by 20; one request to the
    model per task and per batch, versioned instructions (`1`) and the task's schema (OPT-25).
  - **Tasks** (CMA-02): Rename, according to the type's convention (CMA-04), given to the model with
    only the CIs of that type; Normalise the system, the vendor and the model; Reclassify into
    a type of the list.
  - **Data sent** (CMA-07): name, type, environment, system, vendor, model,
    description bounded to 1,000 characters, existing relations. Neither address, nor serial
    number, nor account: not sent, and masked if they appear in a description. No CI
    outside the analysis's perimeter.
  - **Output validated** (CMA-09): a proposal for a CI outside the batch, empty, or a renaming of a
    type without a convention, is discarded and counted; an unchanged value or a second opinion on the
    same field is ignored. The retained ones are dropped (OPT-14), a manager decides on them.
  - **Health check**: the container now declares the Assisted CMDB (OPT-01).
- **Why**: 5a-3 of step 5 of workstream F14 (#367), after the launch (5a-1, #399) and the
  handover to the container (5a-2, #400). The naming convention on the API side (5a-4) and the page (5a-5)
  follow.
- **Proof**: `CmdbTasksTests` (2 tests: fields sent and values masked; proposals
  discarded, ignored, retained) and `AssistedCmdbTests` (2 end-to-end tests: analysis of the
  three tasks, proposals and reports, nothing sensitive nor from another perimeter sent;
  model down, finished analysis not redone). They do not compile on `main`. The OPT-01 test
  now expects both features declared.
- **Files**: `features/SAloha.Features/AssistedCmdb/AssistedCmdb.cs`, `CmdbTasks.cs`,
  `Host/ApiClient.cs`, `Host/ContainerHost.cs`
- **Documentation**: Assisted CMDB (CMA-01, CMA-02, CMA-07, CMA-09 in progress; § 2), architecture
- **Commit**: #367
