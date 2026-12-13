# 🧹 Assisted CMDB

> [Optional feature](optional-features.md) (key `assisted-cmdb`,
> shared `features` container). A language model, on-premises or hosted as the
> Admin chooses, proposes to rename, normalise, reclassify, merge and relate CIs, and helps
> match the assets of the staging area. Its proposals enter the circuit of
> [service configuration management](practices/service-configuration-management.md): a
> manager decides them one by one, with the before and the after, like the relations
> proposed by discovery ([CFG-55](practices/service-configuration-management.md)).
> Rule prefix: **CMA**. Decision: [ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md).

<sub>[← Optional features](optional-features.md) · [Service configuration management](practices/service-configuration-management.md) · [Business rules](business-rules.md)</sub>

## 1. Purpose

A CMDB fed by several sources (manual entry, import, discovery, directory) accumulates
heterogeneous names (“SRV-PAY-01”, “srvpay1”, “Payroll server prod”), systems
written ten different ways, missing types and dependencies that are only written in
the descriptions. The assisted CMDB handles this **text**, which exact rules cannot
read.

What already exists, and that it does not redo:

| Existing | Rule |
|---|---|
| Mandatory staging area: nothing enters the CMDB without reconciliation | [CFG-40](practices/service-configuration-management.md) |
| Matching by serial number, MAC address, host name | [CFG-41](practices/service-configuration-management.md) |
| Relations proposed by discovery (“Hosts”, network flows) | [CFG-55, CFG-56](practices/service-configuration-management.md) |
| Shadow IT, obsolescence | [CFG-42, CFG-47](practices/service-configuration-management.md) |
| Unique name per environment | [CFG-17](practices/service-configuration-management.md) |
| Bulk import | [CFG-30](practices/service-configuration-management.md) |

## 2. How it works

```mermaid
sequenceDiagram
    actor G as Manager
    participant A as API
    participant K as features
    participant L as Language model
    G->>A: starts an analysis (perimeter, tasks)
    A-)K: “analysis requested” event
    K->>A: CIs of the perimeter (internal port)
    K->>K: preselection, pseudonymisation
    K->>L: structured prompt, expected JSON schema
    L-->>K: response
    K->>K: schema validation, tokens restored
    K->>A: proposals, call trace
    A-->>G: proposal queue (before / after)
    G->>A: accepts, corrects or rejects
```

**In the container** (`AssistedCmdb/`): the analysis announced by the feed is only handled as a
queue (replayed after a restart, a finished analysis is not redone). It rereads the
Admin's settings (CMA-12) at each analysis: a task removed since the start is
not handled. Its CIs, the selection or the perimeter page after page, go in batches of 20:
one request to the model per task and per batch, versioned instructions and the task's schema.
Rename only receives the CIs of a type that has its convention (CMA-04), with it. Each
proposal kept is submitted (OPT-14); the report of each batch keeps the analysis
alive; at the end, Done with the number of proposals made and discarded (proposals
refused by CMA-09 or by the API, non-conforming responses). A model that is down or too slow
puts the analysis in failure with its reason.

**Staging area help** (CMA-08): at the end of a discovery job whose option is ticked, and
as long as the Admin has not turned the help off (CMA-12), the container reads the assets it leaves
in the staging area without a match and preselects for each one at most five candidate CIs of the
perimeter (servers and devices not retired, with a name close to the host name, or the one
CFG-41 found in conflict); in requests of 20 assets, the model chooses one, or a type
to create the CI. The asset's short name, the addresses and serial numbers go
pseudonymised: a CI that carries the host name receives the same token. A proposal outside
the candidates is discarded (CMA-09). A model that is down stops the help, which is logged; the
job's next run redoes it.

**Criticality** only targets applications that have none (CFG-43); like
Rename, Normalise and Reclassify, it is accepted by modifying the CI. **Relate** only submits the CIs
whose description cites the name (normalised, four characters at least) or the reference of
another CI of the analysis, in requests of 20 sources, each with only these targets: the
dependencies written in the descriptions, without showing the model the whole CMDB. The
proposed relation targets the source CI, its value is “<target identifier>|<type>”; it
is accepted through its route, with another type if needed, and its refusals follow CFG-03 and CFG-14.

**Merge** does not work in batches of CIs: the container preselects the **candidate
pairs** of the whole analysis (CMA-06), the closest first, and submits them in
requests of 50 at most (fewer if the Admin has set it, CMA-12); a rejected pair, read from
the API, is no longer part of them. Two CIs form a candidate pair if they are of the same
environment, of compatible types (the same, `Other` with any type, `Application` and
`Software`) and with close names once normalised (lower case, without accents or punctuation,
like [ADM-40](administration.md#5-nettoyage-des-doublons)): the same numbers if they both
carry some (“SRV-PAY-01” and “SRV-PAY-02” are two servers), and compacted names 80%
alike, or a distinctive word of one (four letters at least, other than common words such as
“server” or “prod”) present in the other. Without a candidate pair, the model is not
called. For each duplicate, the model names the CI to keep; the submitted proposal
targets the other one (CMA-05).

## 3. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| CMA-01 | **Analysis**: a manager of the perimeter starts an analysis on the whole perimeter or on a selection of CIs (500 at most, fewer if the Admin has set it, CMA-12; `AssistedCmdb:MaxItems`, the operations cap; the whole perimeter too, retired CIs excluded), choosing its tasks among those offered (CMA-02, CMA-12). Only one analysis at a time per perimeter (409 otherwise); without a report from the container for 30 minutes (`AssistedCmdb:StaleMinutes`), an analysis is interrupted, failed, and no longer blocks; it is queued, then In progress, Done or Failed (reason shown, [OPT-28](optional-features.md#4-connecteur-de-modèle-de-langage)) | ✅ | 3 |
| CMA-02 | **Typed proposals** ([OPT-14](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)), each with its target, the before, the after and a short reason: **Rename** a CI according to the convention (CMA-04); **Normalise** how the system, the vendor or the model is written (“Win2019 std” → “Windows Server 2019 Standard”); **Reclassify** a CI into a type of the list (`Application`, `Server`, `Database`, `Network`, `Storage`, `Workstation`, `Software`, `Other`); **Merge** two CIs (CMA-05); **Relate** two existing CIs by a relation of the list (“Depends on”, “Hosts”, “Part of”, “Connects to”); **Criticality** of an application that has none (Vital, Major, Standard, Minor, [CFG-43](practices/service-configuration-management.md)) | ✅ | 3 |
| CMA-03 | **Decision** ([OPT-15](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)): a user who has the right to modify the CI accepts (correcting if needed), rejects or leaves; one by one, or by selection in the queue. Accepting goes through the practice's rules: a rename that breaks uniqueness ([CFG-17](practices/service-configuration-management.md)) is refused (409) and the proposal stays open. The audit log carries the origin “Assisted CMDB” ([OPT-08](optional-features.md#2-activation)) | ✅ | 3 |
| CMA-04 | **Naming convention**, kept by the managers in Settings: a description (500 characters at most) and up to five examples per CI type, sent to the model; an empty description removes the convention. Without a convention for a type, the Rename task does not apply to it | ✅ | 3 |
| CMA-05 | **Merge**: the manager chooses the CI kept (the proposal suggests one). The links, the relations and the staging assets matched with the duplicate are carried over to it, without a relation to itself or twice; the duplicate moves to the **Retired** status, with the reason “Merged into <reference>”; the operation is traced in the audit log of both CIs. Refused (400) between two perimeters or two different environments | ✅ | 3 |
| CMA-06 | **Candidate duplicates**: the container itself preselects the pairs to submit (same perimeter, same environment, compatible types, close names once normalised); the model only judges these pairs, 50 at most per request, and never sees the whole CMDB. A rejected pair is no longer submitted | ✅ (preselection criteria in § 2) | 3 |
| CMA-07 | **Data sent**: name, type, environment, system, vendor, model, description (1,000 characters at most) and existing relations of the analysed CIs, **pseudonymised** ([OPT-24](optional-features.md#4-connecteur-de-modèle-de-langage)): IP and MAC addresses, serial numbers, host names, owners' accounts. No vault identifier or secret. A request only carries CIs of a single perimeter | ✅ | 3 |
| CMA-08 | **Staging area help**: for an asset To reconcile or In conflict that [CFG-41](practices/service-configuration-management.md) has not matched, the assisted CMDB proposes a candidate CI, or a type for the creation, with its reason; the proposal is shown on the asset's record, and the decision stays that of [CFG-40](practices/service-configuration-management.md). It is triggered at the end of a discovery job whose “Analyse with the assisted CMDB” option is ticked | ✅ | 3 |
| CMA-09 | **Validated output** ([OPT-25](optional-features.md#4-connecteur-de-modèle-de-langage)): a proposal that cites an unknown CI or one outside the analysis, a type or a relation outside the list, a relation of a CI to itself or a relation that already exists, or a normalisation of an empty field, is discarded and counted | ✅ | 3 |
| CMA-10 | **Measure**: per task, over 30 and 90 days, the share of proposals accepted, corrected, rejected and expired, the share of non-conforming responses and the duration of the analyses ([OPT-27](optional-features.md#4-connecteur-de-modèle-de-langage)); shown in Administration › Optional features › Assisted CMDB | ✅ (staging area help measured like a task; open ones pending, outside the shares; responses: each valid call returns a conforming one, its discarded responses count as non-conforming, OPT-25; average call duration per task, and average and maximum of the finished analyses; a mostly rejected task is flagged) | 3 |
| CMA-13 | **Measure read by the managers** (decided on 2026-12-05): the CMA-10 decisions per task (decided, shares accepted, corrected, rejected, expired, pending), over the chosen period and in the perimeters they manage, in reporting ([REP-70](reporting.md#10-assisted-features)); the model's responses and the durations stay with the Admin | ✅ | 3 |
| CMA-11 | **Test set**: a fictitious CMDB of at least 50 CIs, with its expected answers (duplicates, types, relations, normalisations), measures each task on at least one model that can run on-premises; the precision per task, the duration and the memory needed are recorded here before the stable version. A task whose measured precision stays below 70% is turned off by default | ✅ (2026-11-24: `demo/donnees/cmdb-assistee.json`, 55 CIs; the container's `CmdbCalibrationTests` harness. Measure on qwen2.5:7b through Ollama, 16 cores without a graphics card, three runs, on the French set: Rename 90%, Criticality 80%, Reclassify 71%; Normalise 41 to 58%, Merge 43 to 50%, Relate 30 to 37%, **turned off by default**; analysis of 6 to 9 min for 55 CIs; 5.1 GB of memory; up to 3,343 tokens per request, an 8,192 context advised. To be measured again on the English set) | 3 |
| CMA-12 | **Settings** (Admin): tasks offered to the managers, maximum number of CIs per analysis and of pairs per request, staging area help turned on or not | ✅ (by default: Rename, Reclassify and Criticality, the others turned off according to CMA-11, 500 CIs, 50 pairs, help turned on; bounds: 20 to 500 CIs, 10 to 50 pairs; a removed task can no longer be started (400) and is no longer handled; with the help turned off, the discovery job's option is hidden and the container no longer receives assets; each changed setting is traced, [OPT-07](optional-features.md#2-activation)) | 3 |

## 4. Interface

| Place | Content | Status |
|---|---|---|
| Configuration › **Assisted CMDB** (managers) | The proposal queue first: counted badges per task, perimeter and CI filters, before and after side by side, decision one by one or by selection (“select all”, a locked batch with its progress); “Start an analysis…” (CMA-01) opens on request, the history of analyses is collapsed; the share accepted over 30 days in one line for the Admin (CMA-10) | ✅ (the six tasks; outdated ones flagged, across every managed perimeter; a merge shows the retired duplicate and the CI that receives it, and is decided by keeping one or the other, by selection the suggested CI; a relation shows its type and its target) |
| Reporting › Assisted features (managers) | Decisions per task over the period and the managed perimeters (CMA-13, REP-70) | ✅ |
| CI record | “Proposals” box while open ones remain; a merge or a relation cites the other CI there, can be rejected, and is decided in the queue | ✅ |
| Staging area, list and record of an asset | In the list, each asset's open proposal (“Assisted”, never a CI out of scope); on the record, a candidate CI or type proposal (CMA-08), with its reason: “Reconcile with …” or “Create as …” (prefilled form), or reject it; the decision stays that of the reconciliation | ✅ |
| Settings › Discovery, scan job | “Analyse with the assisted CMDB” option (CMA-08), visible when the assisted CMDB is turned on and the staging area help set (CMA-12) | ✅ |
| Settings › Naming convention | Description and examples per CI type (CMA-04); a single “Save the changes”, the modified types flagged (“Modified, not saved”) | ✅ |
| Administration › Optional features › Assisted CMDB | Settings (CMA-12), measure (CMA-10) | ✅ (assisted CMDB turned on; measure over 30 or 90 days, per task: decided shares, pending, non-conforming responses, average call; duration of the analyses) |

## 5. API

| Route | Policy | Role |
|---|---|---|
| `POST /api/assisted-cmdb/analyses` (perimeter, tasks, chosen CIs) | Manager of the perimeter | Start an analysis (CMA-01): `{ perimeterId, tasks: ["rename" \| "normalize" \| "reclassify" \| "merge" \| "relate" \| "criticality"], configurationItemIds? }`; without `configurationItemIds`, the whole perimeter except retired CIs; `202` and the analysis “Queued”; 400 unknown task or not offered (CMA-12), empty selection, out of the perimeter or too large; 403 not a manager; 409 an active analysis |
| `GET /api/assisted-cmdb/analyses?perimeter=`, `GET /api/assisted-cmdb/analyses/{id}` | Manager of the perimeter | Follow up (CMA-01): `{ id, perimeterId, perimeterName, tasks, wholePerimeter, itemCount, status, reason, proposalCount, rejectedCount, requestedBy, requestedAt, startedAt, finishedAt }`; without `perimeter`, the last 50 of the managed perimeters; an analysis of another perimeter: 404 |
| `GET /api/assisted-cmdb/proposals?perimeter=&task=` | Manager of the perimeter | Proposal queue (CMA-03): open assisted CMDB proposals on the CIs of the managed perimeters, the oldest first (200): `{ id, ciId, ciReference, ciTitle, perimeterId, task, field, before, after, reasons, createdAt, stale, other }`; task deduced from the field; unknown task: 400. A merge (`field` `merge`, `after`: identifier of the other CI) describes the other CI, which the proposal suggests keeping, and a relation (`field` `relation`, `after`: “<target>|<type>”) its target: `other { id, reference, title }` (null if it is not visible); they are outdated if either of the two has changed |
| Decision | — | Shared proposal routes ([OPT-15](optional-features.md#6-api)); a merge is accepted through the following route, and rejected through the shared route |
| `POST /api/assisted-cmdb/proposals/{id}/merge` `{ keepId }` | Manager of the perimeter (the merge retires a CI, CFG-12) | Merge (CMA-05): `keepId`, one of the two CIs; keeping the one the proposal suggests accepts it, keeping the other corrects it. `200 { kept, retired, links, relations, assets }` (links, relations and staging assets carried over). The duplicate's links and relations removed and recreated on the CI kept, each traced; a “Merge” line in the log of both CIs (like [ADM-41](administration.md#5-nettoyage-des-doublons)), the duplicate's transition with the reason “Merged into <reference>”, origin “Assisted CMDB”; the other open proposals on the duplicate expire. 400: CI kept outside the pair, CIs of two perimeters or two environments, retired CI; 403 not a manager; 404 proposal not found, decided or invisible; 409 outdated (either of the two modified since) |
| `POST /api/assisted-cmdb/proposals/{id}/relate` `{ type? }` | User who sees both CIs (PER-08), as when relating by hand | Relation (CMA-02): `type` absent, the one proposed (accepted); another one, from the list, corrects it. `200 { id, type, target }`; the relation is created with the origin “Assisted CMDB” in the log (“Link added”). 400 type outside the list, retired CI (CFG-14), invisible target; 404 proposal not found, decided or invisible; 409 relation already existing (CFG-03) or outdated proposal |
| `GET /internal/assisted-cmdb/declined-pairs?perimeter=` | `features` container token, assisted CMDB turned on | CMA-06: pairs of the perimeter whose merge was rejected, `[[a, b]]` (`a < b`), which the container no longer submits to the model, as long as the decision is kept (13 months, [OPT-17](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) |
| `GET /api/assisted-cmdb/naming`, `PUT /api/assisted-cmdb/naming/{ciType}`; `GET /internal/assisted-cmdb/naming` | User (read), manager of at least one perimeter (write, PER-13); container token, assisted CMDB turned on | Naming convention (CMA-04): `[{ ciType, description, examples, updatedAt, updatedBy }]` in the order of the types; `PUT { description, examples }`, a type of the list (400 otherwise), 500 characters and 5 one-line examples at most; empty description: convention removed (204). The container reads `[{ ciType, description, examples }]` |
| `GET /api/assisted-cmdb/settings` | Manager (User), assisted CMDB turned on | CMA-12, what the interface needs: `{ tasks, maxItems, stagingHelp }` (`maxItems`: the setting, under the operations cap) |
| `GET`, `PUT /api/admin/features/assisted-cmdb/settings`; `GET /internal/features/assisted-cmdb/settings` | Admin; container token, assisted CMDB turned on | Settings (CMA-12, [OPT-02](optional-features.md#6-api)): `{ tasks, maxItems, pairsPerRequest, stagingHelp }`; tasks sorted in the order of the list, without duplicates; 400 unknown task, out of bounds; each changed setting traced in the audit log |
| `GET /api/admin/assisted-cmdb/metrics` | Admin, assisted CMDB turned on | Measure (CMA-10): `{ windows: [{ days: 30 \| 90, tasks: [{ task, label, decided, accepted, corrected, rejected, expired, pending, acceptedShare, correctedShare, rejectedShare, expiredShare, calls, responses, nonConforming, nonConformingShare, failedCalls, averageCallMs }], analyses: { done, failed, averageSeconds, longestSeconds } }] }`; the six tasks then `staging` (staging area help); shares in per cent of the decided ones (accepted, corrected, rejected, expired); responses: discarded (OPT-25) plus conforming (one per valid call), according to the traces (OPT-27); duration of the Done analyses, from start to finish |
| `GET /internal/assisted-cmdb/analyses/{id}`, `PUT /internal/assisted-cmdb/analyses/{id}` | `features` container token, assisted CMDB turned on | Analysis announced by the feed (`analysis.requested`): `{ id, perimeterId, tasks, configurationItemIds, status, itemCount }` (`configurationItemIds` null: the whole perimeter). Report (CMA-01): `{ status, reason, proposalCount, rejectedCount }`; Queued → In progress or Failed, In progress → In progress (next batch, the analysis stays alive), Done or Failed; a finished analysis no longer changes (409); Failed without a reason: 400 (OPT-28) |
| `GET /internal/configuration-items?perimeter=&after=`, `?ids=` | `features` container token | CIs of a perimeter except retired ones, 200 per page by increasing identifier, assisted CMDB turned on (403 otherwise: triage only reads designated CIs); or designated CIs, 50 at most (OPT-13) |
| `GET /internal/discovery/staging?job=` | `features` container token, assisted CMDB turned on | CMA-08: at the end of a discovery job (`discovery.finished`), the job `{ id, perimeterId, assistedCmdb, lastStatus }` and its assets left in the staging area without a match (To reconcile without a CI, or In conflict; 500 at most); none without the job's option, nor with the staging area help turned off (CMA-12); 404 unknown job |
| `GET /api/discovery/staging/{id}/proposals`, `POST /api/discovery/staging/{id}/proposals/{proposal}/reject` | Manager of the asset's perimeter, like the staging area | CMA-08: the asset's open proposals `{ id, field, before, after, reasons, createdAt, stale, candidate }` (`candidate`: the candidate CI, from the perimeter); reject without deciding about the asset (204). The reconciliation (`POST …/reconcile`, CFG-40) decides the open proposals: accepted if it follows them, corrected otherwise; ignoring the asset rejects them |
| `POST /internal/language-model/calls` (trace) | `features` container token | Reports from the container (OPT-27) |
| `POST /language-model/test`, `GET /health` (`features` container) | Container token | Called by the API ([OPT-26](optional-features.md#4-connecteur-de-modèle-de-langage), OPT-01) |

## 6. Acceptance scenarios

- **CMA-03** — *Given* a proposal “Rename srvpay1 to SRV-PAY-01” while a CI SRV-PAY-01 exists in Production, *when* the manager accepts it, *then* the API refuses (409, CFG-17) and the proposal stays open.
- **CMA-05** — *Given* two CIs “Payroll server prod” and “SRV-PAY-01”, each linked to incidents, *when* the manager accepts the merge keeping SRV-PAY-01, *then* the links and relations are carried over, “Payroll server prod” moves to Retired with the reason “Merged into …”, and both histories trace it.
- **CMA-06** — *Given* a pair rejected as “not a duplicate”, *when* a new analysis runs, *then* the pair is not submitted to the model.
- **CMA-07** — *Given* an analysis of the Headquarters perimeter, *then* no request to the model contains a CI of the Factory, nor an IP or MAC address or a serial number in clear text.
- **CMA-09** — *Given* a model response that proposes “Relate CI-2026-0012 Hosts CI-2026-0012”, *then* the proposal is discarded and counted among the non-conforming ones.

## 7. Outside this version

- **NIS 2 scope of a CI** (`Nis2Scope`): the directive qualifies **entities**
  (essential or important), and attaching an asset to the regulatory scope
  is the organisation's decision; it is not proposed by a model. The NIS 2 evidence
  fed by discovery stays with work stream F13 ([action plan](../action-plan.md)).
- **Bulk application without review**: never ([ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md)).
