# 🎛️ Optional features

> What the Admin turns on or off in the console: [assisted ticket triage](assisted-ticket-triage.md),
> the [assisted CMDB](assisted-cmdb.md) and the [MCP server](mcp-server.md);
> [assisted drafting](assisted-drafting.md) is specified (work stream F17). They run
> **outside the API**: assisted triage, the assisted CMDB and any future feature in
> a shared container, `features`; the MCP server in its own, `mcp`. The API keeps the
> core: activation, proposals, audit log. This document describes this core, the
> contract between the API and the `features` container, and the language model connector. Rule prefix: **OPT**.
> Conventions (✅ / 🔜, batches): [business rules](business-rules.md#3-conventions-of-this-reference).
> Decisions: [ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md),
> [ADR-0024](../decisions/adr-0024-mcp-server-separate-read-only-container.md),
> [ADR-0030](../decisions/adr-0030-assisted-drafting.md) (proposed).
> <!-- site:hors -->Work stream [F14](../action-plan.md#fonctionnalités-optionnelles-f14), delivered on 2026-11-24,
> before the stable version.<!-- /site:hors -->

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Administration](administration.md) · [Security](security.md) · [Operations](operations.md) · [Glossary](glossary.md)</sub>

## 1. The features

| Feature | Key | Container | What it does | Depends on | Rules | Status |
|---|---|---|---|---|---|---|
| [Assisted ticket triage](assisted-ticket-triage.md) | `assisted-ticket-triage` | `features` | Suggests an incident's category, service, group and impact; reports the open incidents that seem linked | Embeddings service (optional: without it, rules and words only) | TRI | ✅ |
| [Assisted CMDB](assisted-cmdb.md) | `assisted-cmdb` | `features` | Proposes to rename, reclassify, merge and relate CIs, and helps match the staging area | Language model (§ 4) | CMA | ✅ |
| [MCP server](mcp-server.md) | `mcp-server` | `mcp` | Opens S-Aloha read-only to the users' assistants, with each user's rights | — | MCP | ✅ |
| [Assisted drafting](assisted-drafting.md) | `assisted-drafting` | `features` | Prepares, on request, the draft of a knowledge article or of a major incident review, with checked facts | Language model (§ 4) | RED | 🔜 |

```mermaid
flowchart LR
    U(["Browser"]) --> W["web<br/>nginx"]
    C(["Assistant<br/>MCP client"]) -- "/mcp" --> W
    W -- "/api/" --> A["api<br/>core"]
    W -- "/mcp" --> M["mcp"]
    M -- "public routes,<br/>personal token" --> A
    F["features<br/>assisted triage, assisted CMDB,<br/>features to come"] -- "internal port:<br/>events, reads,<br/>proposals" --> A
    A -- "suggestions while typing<br/>(short timeout)" --> F
    F -.-> E["embeddings"]
    A -.-> E
    F -.-> L["language model<br/>on-premises or hosted"]
    A --> D[("db")]
```

No optional container accesses the database. Each one sits in a compose profile
(`fonctionnalites`, `mcp`): a stopped container leaves its features
unavailable, nothing else. The embeddings service stays apart: search, a core
function, depends on it ([ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md)).
A future feature joins the `features` container, without another image or profile.

## 2. Activation

| ID | Rule | Status | Batch |
|---|---|---|---|
| OPT-01 | **Available, turned on, turned off**: a feature is **available** when the address of its container is configured (`Features:Url` for the `features` container, `Mcp:Url` for `mcp`) and the container answers its health check, recognises its token (OPT-10) and declares the feature among its own; it is **turned on** by the Admin. At installation, all are turned off | ✅ | |
| OPT-02 | **Administration › Optional features** (Admin): for each one, state (unavailable, off, on), state of the container (reachable, version, last check), dependencies and their state, its own settings, date and author of the last change; “Turn on” and “Turn off” buttons, with a confirmation | ✅ | |
| OPT-03 | **Activation refused** (400, reason shown) if the container is unreachable, if its token is refused, or if a mandatory dependency is missing (assisted CMDB without a language model set). A missing optional dependency (triage's embeddings service) does not prevent activation: the page says what is missing and what the feature does without it | ✅ (assisted drafting without a language model set: likewise, F17 step 1) | |
| OPT-04 | **Turned off = absent**: the API answers 404 on the feature's routes, refuses its internal routes to the container (403) and no longer serves it its events; the container does not run a turned-off feature; the interface shows no menu entry, box or setting; its page, opened from a kept address, says that it is not turned on and, to the Admin, where to turn it on. `GET /api/features` (any signed-in user) returns only the list of the keys turned on, which the interface's registry reads at sign-in and when the console opens. Turning off takes effect in less than 30 seconds | ✅ | |
| OPT-05 | **Container lost**: a turned-on feature whose container no longer answers stays turned on (all those of the `features` container at once); the Health page flags it “Degraded”, its suggestions and proposals already produced stay visible, and nothing is blocked in the practices | ✅ | |
| OPT-06 | **Data kept**: turning a feature off deletes nothing; its proposals stay in the database and reappear when it is turned on again. What a container holds in memory (triage's index of open incidents) is rebuilt at its startup | ✅ (activation and turning off delete nothing; proposals: OPT-14, triage index: TRI-06) | |
| OPT-07 | **Traceability**: each activation, turning off or modified setting is traced in the audit log (type `setting`, reference “Features”, field: the feature's name, values “Off” and “On”); a request that changes nothing writes nothing; the **Health** page ([ADM-20](administration.md#3-health)) lists each turned-on feature, its container and its dependencies | ✅ | |
| OPT-08 | **Origin of the changes**: each audit log line carries an origin (`Origin`): “Manual” by default, “Assisted ticket triage” or “Assisted CMDB” when the change applies a proposal (OPT-14). The global log shows it, filters it and exports it (“Origin” column); the History tab of the records marks it on the lines that do not come from manual entry, and can be filtered by origin when it counts several. Earlier lines count as “Manual” | ✅ (origin “Assisted drafting” included, [RED-10](assisted-drafting.md)) | |

## 3. Contract between the API and the features container

Applies to the `features` container: assisted ticket triage, the assisted CMDB and the features to come. The MCP server only acts for a
user, with their personal token, on the public routes: it uses neither the internal
port nor the event feed ([MCP-02](mcp-server.md)).

| ID | Rule | Status | Batch |
|---|---|---|---|
| OPT-10 | **Container token**: a secret for the `features` container, provided by the environment to the API (`Features:Token`) and to the container; each call, in either direction, carries it as `Authorization: Bearer`. A token that is missing or shorter than 32 characters opens nothing (401); the token is compared in constant time; a sample value from the compose file is refused outside demo mode ([S7](../action-plan.md#5-avant-une-mise-en-production)). The token only opens the internal routes of the turned-on features (API section of their document); it is never logged | ✅ | |
| OPT-11 | **Internal port**: the internal routes (`/internal/…`) listen on a second port of the API (`Features:InternalPort`, `8081`, opened by the image with `ASPNETCORE_HTTP_PORTS=8080;8081`), published nowhere and not forwarded by nginx (which answers 404 there, `frontend/nginx.conf`); on the public port, they do not exist (404), and on the internal port nothing else answers but these routes and the `/health` probes. The port is that of the connection, never the `Host` header | ✅ | |
| OPT-12 | **Event feed**: the API writes into a feed (`FeatureEvents`: increasing number, type, record type and identifier, perimeter, date) the events useful to the turned-on features: incident created, modified, resolved, deleted; CI created, modified, retired; staging asset created; discovery job finished; analysis requested. The container reads `GET /internal/events?after=<number>` only the types of the turned-on features, at its own pace: stopped, it catches up when it starts again. Saving a record never waits for the container. The feed is kept 7 days (`Features:EventRetentionDays`); a container whose cursor precedes the purged events receives `gap: true` and starts again from a full state (OPT-06). Without a turned-on feature that reads it, an event is not written; a writing failure never makes the save fail | ✅ (assisted drafting: draft requested, `drafting.requested`, [RED-02](assisted-drafting.md), F17 step 1) | |
| OPT-13 | **Reads**: the internal read routes return the **same views** as the public API ([ADR-0016](../decisions/adr-0016-api-responses-as-dtos.md)). A call made for a user (OPT-15) carries that user's visible perimeters, which the API applies ([RAG-13](search.md)); a background job reads within the perimeter of the record it handles, and never beyond | ✅ (triage reads, [§ 5](assisted-ticket-triage.md#5-api): an incident and its linked CIs, neighbours, CIs, services, categories; open incidents with the correlation, TRI-06; those of the assisted CMDB, [§ 5](assisted-cmdb.md#5-api): analyses, CIs of a perimeter, conventions, rejected pairs, staging area, settings; those of assisted drafting, [§ 5](assisted-drafting.md#5-api): the request, then the record, its links, its comments and its timeline with the requester's rights, kept with the request, RED-03) | |
| OPT-14 | **Proposals**: the only writes allowed to the container are `POST /internal/proposals` and triage's report of probable outages (`POST /internal/outages`, [TRI-07](assisted-ticket-triage.md#5-api), decision of 2026-11-23); a proposal carries: feature, targeted record (type and identifier), field, proposed value, reasons (1,000 characters at most) and cited records (20 at most), possible confidence (between 0 and 1, indicative, never used to apply). The API refuses a turned-off feature (403), an unknown target (404), a field that this feature does not propose, a value outside the field's closed list or equal to the current value (400); it reads the **value before** on the record itself. Only one open proposal per feature, record and field, like one line per field in the box: an identical proposal is not created again (its reason updated if it has changed), and a new value replaces the field's open proposal in place (200, same identifier; 201 otherwise). A value that the agent discarded, rejected or corrected with another value is not proposed again on the same target (200, identifier of the discarded proposal, nothing created). The proposal's perimeter is that of its target. Fields that can be proposed: incident `impact`, `category`, `serviceId`, `owner` (AD group) for assisted triage; CI `title`, `ciType`, `criticality`, `operatingSystem`, `vendor`, `model` for the assisted CMDB; staging asset `matchedCiId` (candidate CI: from the asset's perimeter, server or device, not retired) and `ciType` (type for the creation), decided at reconciliation ([CMA-08](assisted-cmdb.md#3-rules)). **Merge** (CI `merge`, [CMA-05](assisted-cmdb.md#3-rules)): the value is the identifier of the other CI, which the proposal suggests keeping, mergeable with the target (same perimeter, same environment, neither retired, 400 otherwise) and cited; the proposal covers the **pair**, in either direction: several stay open on one CI, an open pair submitted again is refreshed in place, a rejected or corrected pair is no longer proposed. **Relation** (CI `relation`, [CMA-02](assisted-cmdb.md#3-rules)): the value is “<target identifier>|<type>”, a relation that can be created (type of the list, neither to itself, nor with a retired CI, nor between perimeters, nor already existing; 400 otherwise); oriented pair, target cited, same rules as a merge | ✅ (assisted drafting, F17 step 1: text fields `article` (incident) and `description` (problem), value up to 8,000 characters — an article's draft, JSON of its type, title, summary, content and keywords, up to 12,000 —, `Proposals.After` column widened, a proposal that carries its **requester** and its **request** (`requestId`), the only one who sees and decides it, [RED-09](assisted-drafting.md)) | |
| OPT-15 | **Decision**: a proposal is decided by a user who has the right to modify its target ([PER-06](perimeters.md)). **Accepting** goes through the practice's modification route (`PUT /api/<practice>/{id}`) with the `X-S-Aloha-Proposal: <identifier>` header: all the practice's rules apply (400, 409, transitions), the audit log carries the feature's origin (OPT-08), and the proposal is **accepted** if the value kept is the proposed value, **corrected** otherwise. A suggestion applied **while typing** is declared at creation through the `X-S-Aloha-Suggestions` header ([TRI-09](assisted-ticket-triage.md#5-api)): it becomes an accepted proposal, and its log line carries the feature's origin. A **merge** or a **relation** is not accepted through the modification (400): through its route, `POST /api/assisted-cmdb/proposals/{id}/merge` or `…/relate` ([CMA-05, CMA-02](assisted-cmdb.md#5-api)). **Rejecting**: `POST /api/<practice>/{id}/proposals/{proposal}/reject`. A proposal whose target has been modified since its creation is **outdated**: the list flags it, it can no longer be accepted (409) and the container recomputes it; recomputed, it is refreshed (value before, reasons, sources, date) and becomes acceptable again. A proposal already decided, or from a turned-off feature, is not found (404). A reason that cites a record invisible to the user, or gone, does not show it | ✅ (assisted drafting, F17 step 1: an article draft is accepted by its creation, `POST /api/assisted-drafting/proposals/{id}/article`; a draft is **never outdated or recomputed**: the list says that the record has changed, `changed`, [RED-09](assisted-drafting.md); “Redo” at step 3) | |
| OPT-16 | **Calls from the API to the container**: reserved for the responses a screen waits for (suggestions while typing, [TRI-02](assisted-ticket-triage.md)); 2-second timeout at most; a failure, a timeout or an absent container return an empty response, logged, never an error on screen. The API does not call the container for a turned-off feature; the log names the path and the cause, never the token or the text sent; a response is 1 MiB at most | ✅ (first call: `POST /api/triage/suggest`, suggestions while typing, TRI-02) | |
| OPT-17 | **Retention**: an open proposal expires 30 days after its creation; a decided proposal is kept 13 months, then purged by a daily job; the monthly counters (accepted, corrected, rejected, expired, per feature and per field: `ProposalCounts` table) are kept. A proposal is deleted with its target | ✅ | |

## 4. Language model connector

In the `features` container, shared by the features that need it:
today, the [assisted CMDB](assisted-cmdb.md) and [assisted drafting](assisted-drafting.md). Assisted ticket triage does without it.

| ID | Rule | Status | Batch |
|---|---|---|---|
| OPT-20 | **Settings** (Admin, Administration › Optional features › Language model), a single row in the database like SMTP ([ADM-60](administration.md#7-mail-and-storage)): turned on or not, location (**on-premises** or **hosted outside the IT estate**), http(s) address of the model's API (`…/v1`), model name, optional key, request timeout (10 to 300 s, 120 by default), maximum size of a response | ✅ | 3 |
| OPT-21 | **Single format**: `POST {address}/chat/completions`, the chat completion format spoken by the common inference servers (Ollama, vLLM, LocalAI, llama.cpp) and most hosted offers; JSON output requested according to the task's schema when the server allows it (`response_format`); a server that refuses it receives the schema through the instructions only. No other model client | ✅ | 3 |
| OPT-22 | **Location**: the address is resolved when saved and at each call. A host that resolves outside the private, loopback and link-local ranges (RFC 1918, RFC 4193, `127.0.0.0/8`, `::1`, `169.254.0.0/16`) is only accepted if the declared location is “hosted outside the IT estate”; otherwise 400 when saved, and no call afterwards. Declaring a hosted model requires an explicit confirmation; the page then shows it permanently (“the data sent to the model leaves the IT estate”) and reminds you to record it in the record of processing activities. Each change of location is traced (OPT-07) | ✅ | 3 |
| OPT-23 | **Key** encrypted by the vault (`Discovery:VaultKey`, like [ADM-62](administration.md#7-mail-and-storage)), never returned to the interface. The `features` container receives the settings, key included, through an internal route (`GET /internal/language-model`), reread at each call to the model: a change applies from the next call; it writes it nowhere | ✅ | 3 |
| OPT-24 | **Minimal, pseudonymised data**: only the fields useful to the task are sent. IP and MAC addresses, host names and FQDNs, serial numbers, accounts and email addresses are replaced by stable tokens for the duration of a request (`IP_1`, `HOST_3`, `ACCOUNT_2`), and restored in the response. No vault secret is sent. The rule applies on-premises as well as outside the IT estate | ✅ (a value declared by the caller is only replaced whole, never inside a word or a longer address; an email is replaced whole, before the declared values; assisted drafting: the `firstname.lastname` names that the directory knows are declared as accounts, [RED-08](assisted-drafting.md), #541) | 3 |
| OPT-25 | **Validated output**: the response is read as JSON and validated against the task's schema; a non-conforming response, or one that cites an unknown token or reference, is discarded and counted, and tried again once at most. A model output is never run or read as an instruction: it only produces proposals (OPT-14) | ✅ | 3 |
| OPT-26 | **Test** with the saved settings, even turned off: a short request goes through the `features` container, along the same path as a task (pseudonymisation, schema, tokens: the model must copy a host name's token); the page shows the result (model reachable, duration, valid JSON output or not) or the error message, without a secret, like [ADM-63](administration.md#7-mail-and-storage) | ✅ | 3 |
| OPT-27 | **Trace** of each call, returned to the API: feature, task, model, location, prompt template version, SHA-256 hash of the pseudonymised input, duration, outcome (valid, non-conforming, timeout, error). Neither the prompt nor the response in clear text. Kept 90 days (`Features:LanguageModelCallRetentionDays`); the test is traced by the API under `language-model` / `test`; the feature's page draws its counters from it | ✅ | 3 |
| OPT-28 | **Load**: each feature has its work queue in the container, so that a long analysis does not delay another; one request to the model at a time, bounded timeout (OPT-20); a model that is down puts the current analysis in failure, reason shown, without blocking anything else | ✅ (assisted drafting included, F17 step 2: a request that a user waits for goes before the next batch of a background analysis, `LanguageModel/ModelGate.cs`, [RED-04](assisted-drafting.md)) | 3 |

## 5. Interface

| Place | Content | Status |
|---|---|---|
| Administration › Optional features | State table at the top (each feature leading to its card: nothing to do, ready to turn on, prerequisite to set, container unreachable); the language model, prerequisite of the assisted CMDB, before the cards; state of the three features, containers, dependencies, activation and turning off confirmed in the shared dialog (OPT-01 to OPT-03); settings and measure collapsed, opened when the address targets the card | ✅ |
| Administration › Optional features | Each feature's own settings; **Language model** card, set and tested before turning on the assisted CMDB: settings, permanent warning for a hosted model, test, counters of the calls of the last 30 days (OPT-20 to OPT-27) | ✅ (settings and measure of assisted triage, [TRI-10, TRI-13](assisted-ticket-triage.md); of the assisted CMDB, [CMA-10, CMA-12](assisted-cmdb.md#3-rules); assisted drafting settings, [RED-13](assisted-drafting.md)) |
| Administration › Health | One line per container (`features`, `mcp`) configured or carrying a turned-on feature, and per turned-on feature (OPT-05, OPT-07) | ✅ |
| History tab, global log | Origin marked and filtered; “Origin” column of the export (OPT-08) | ✅ |
| Practices concerned | Shared proposals box (`core/components/Proposals.jsx`): one line per field, visible reason and sources, accept, correct, reject; specific to each feature through its fields ([triage](assisted-ticket-triage.md#4-interface), [CMDB](assisted-cmdb.md#4-interface)) | ✅ (assisted triage, incident record; assisted CMDB at step 5; assisted drafting's drafts do not appear there: they have their own review, [§ 4](assisted-drafting.md#4-interface)) |

## 6. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/features` | User | Keys of the turned-on features (OPT-04) |
| `GET /api/admin/features`, `PUT /api/admin/features/{key}` | Admin | State, activation, turning off, own settings (OPT-01 to OPT-03) |
| `GET`, `PUT /api/admin/features/{key}/settings`; `GET /internal/features/{key}/settings` | Admin; `features` container token, internal port, feature turned on (403 otherwise) | A feature's own settings (OPT-02, OPT-07), as JSON on its row: those of assisted triage ([TRI-13](assisted-ticket-triage.md#5-api)) and of the assisted CMDB ([CMA-12](assisted-cmdb.md#5-api)); another key: 404; each changed setting traced |
| `GET/PUT /api/admin/settings/language-model`, `POST …/language-model/test`, `GET …/language-model/usage?days=` | Admin | Language model (OPT-20 to OPT-27): `{ enabled, location, url, model, key, timeoutSeconds, maxResponseKb, confirmHosted }`; `key` absent: unchanged, empty: cleared, never returned (`hasKey`); http(s) address ending with `/v1`, resolved: outside the IT estate, 400 except “Hosted outside” confirmed (`confirmHosted`, once at each move to hosted); `dataLeavesSi` for the permanent warning. Test (OPT-26): saved settings, even turned off, the assisted CMDB turned off included; `{ ok, message, outcome, durationMs }`, without a secret; 400 without an address or a model; timeout: twice that of the model, plus 10 s. Counters (OPT-27): `{ days, rows: [{ feature, outcome, count, averageMs, rejected, last }] }`, 1 to 90 days |
| `GET /api/<practice>/{id}/proposals`; `PUT /api/<practice>/{id}` with `X-S-Aloha-Proposal`; `POST /api/<practice>/{id}/proposals/{proposal}/reject` | User, right to modify the target | Open proposals of a visible record, acceptance (or correction) through the practice's route, rejection (OPT-15) |
| `POST /internal/proposals` | `features` container token, internal port | Submission of a proposal (OPT-14): `201` or `200` (duplicate), `{ "id", "created" }` |
| `POST /internal/outages` | `features` container token, internal port, triage turned on | Report of a probable outage (TRI-07): `201` (group formed, managers notified) or `200` (group updated, or closed: `{ "id", "closed": true }`) |
| `GET {Features:Url}/health`, `GET {Mcp:Url}/health` (containers) | `features` container token; none for `mcp` | Health check (OPT-01): `200` and `{ "version": "…", "features": ["<key>", …] }`; `401` or `403`: token refused; 3 s at most |
| `GET /internal/events?after=<number>&limit=<500 at most>` | `features` container token, internal port | Event feed (OPT-12): `{ "events": [{ "id", "type", "entityType", "entityId", "perimeterId", "at" }], "next", "gap" }`; types: `incident.created`, `incident.updated`, `incident.resolved`, `incident.deleted` (assisted triage); `ci.created`, `ci.updated`, `ci.retired`, `ci.deleted`, `staging.created`, `discovery.finished`, `analysis.requested` (assisted CMDB: analysis started, entity `cmdb-analysis`, CMA-01); 403 without a turned-on feature |
| `GET /internal/language-model`; `POST /internal/language-model/calls` | `features` container token, internal port, assisted CMDB turned on (403 otherwise) | The model's settings, key included, decrypted for the container only (OPT-23); trace of a call (OPT-27): `{ feature, task, model, location, promptVersion, inputHash, durationMs, outcome, attempts, rejected, error }`, `201`; unknown outcome, feature or hash: 400 |
| `POST {Features:Url}/language-model/test` (container) | `features` container token | Test (OPT-26): receives the saved settings, key included, even turned off, and returns `{ "call": <trace> }` (feature `language-model`, task `test`) |
| Reads specific to each feature | `features` container token, internal port | Contract (OPT-13) |

## 7. Operations

- **Internal port**: the API image listens on `8080` (public) and `8081` (internal, OPT-11);
  `8081` is never published (no `ports:` line), the `features` container reaches it on the
  compose network (`http://api:8081`).
- **Compose profiles**: `fonctionnalites` (`features` container, image
  `s-aloha-features`) and `mcp` (`mcp` container, with the MCP server). The `features`
  container receives the address of the API's internal port (`Api__Url`), its token
  (`FEATURES_TOKEN`), the address of the embeddings service; the API receives its address
  (`FEATURES_URL`, `http://features:8080`) and the same token
  ([operations](operations.md#optional-features)). Outside development, the
  sample token of `docker-compose.demo.yml` makes the API refuse to start, as well as the
  container, except in demo mode (S7). The `mcp` container only receives the address of the API's
  public port (`Api__Url`, `http://api:8080`); the API receives its own (`MCP_URL`,
  `http://mcp:8080`); nginx forwards `/mcp` to it (404 without the container).
- **On-premises language model**: an inference server in the OPT-21 format, on the
  organisation's network. The memory and response time needed depend on the
  model; the assisted CMDB's test set ([CMA-11](assisted-cmdb.md)) measures and
  records them.
- **Connector, container side**: a single client (`LanguageModel/LanguageModelClient.cs`),
  one request to the model at a time (those a user waits for first, `ModelGate`),
  temperature 0. It rereads the settings at each call;
  each connection resolves the host and refuses an address outside the IT estate if the model is declared
  “on-premises” (OPT-22), without following a redirect or going through an HTTP proxy. The
  common instructions recall that the message only contains data and that the tokens
  are copied; the response is read (`json` fences and `<think>` reasoning block tolerated),
  validated against the task's schema (a subset of JSON Schema: type, required fields,
  properties, `additionalProperties: false`, items, allowed values, lengths), then
  restored in its strings only. A discarded response (not JSON, outside the schema, unknown token or
  reference, larger than the maximum size) is tried again once; a timeout
  or an error is not. Each call of a feature returns its trace to the API
  (`POST /internal/language-model/calls`, OPT-27: outcome, attempts, discarded responses, duration,
  hash of the pseudonymised input); a trace not returned is logged, the task
  continues. The test (OPT-26) returns its own to the API, which keeps it.
- **Event feed, container side**: the container reads the feed every 5 seconds
  (`Events:PollMilliseconds`), page after page when it is behind; without a turned-on
  feature (403) or with the API unreachable, it tries again every 30 seconds
  (`Events:IdleMilliseconds`). Its cursor lives in memory: at each startup, it rereads the feed
  kept by the API (7 days), and a proposal submitted again identically is not created again
  (OPT-14). Each feature has its queue and its runner (OPT-28). At the first event after its startup, triage rebuilds its index of open incidents (`GET /internal/incidents/open`, vectors from the embeddings service in batches of 32) and reports the probable outages of the moment again; the API does not notify again about a group it knows. Triage settings (TRI-13) are reread with the catalogues, once a minute at most; a turned-off suggestion is no longer proposed, and with the probable outage turned off, the reported groups close.
- **Demo mode**: the `features` container starts automatically, without the profile
  (`profiles: !reset []` in `docker-compose.demo.yml`, Docker Compose 2.24 or later), with
  only assisted ticket triage turned on by the sample data; the assisted CMDB and the
  MCP server stay turned off (no language model in the demo). See
  [operations § Demo mode](operations.md#demo-mode).
- **Backup**: nothing to back up in the containers; proposals, settings and
  traces are in the database.

## 8. Acceptance scenarios

- **OPT-03** — *Given* the `features` container stopped, *when* the Admin turns on assisted ticket triage, *then* the API refuses (400 “Container unreachable”) and nothing is traced as turned on.
- **OPT-04** — *Given* assisted triage turned on then off, *when* a user opens an incident, *then* no suggestions box appears, `GET /api/features` no longer contains its key, and `GET /api/incidents/{id}/triage` answers 404.
- **OPT-11** — *Given* a `GET /internal/events` request addressed to nginx, *then* it answers 404; addressed to the internal port without a token, 401.
- **OPT-12** — *Given* the triage container stopped while three incidents are created, *when* it restarts, *then* it reads the three events and produces their suggestions, and no creation waited.
- **OPT-15** — *Given* a proposal “Category: Email” on an incident, *when* an agent accepts it, *then* the incident carries the category, and the audit log traces the modification with the origin “Assisted ticket triage”; *when* the incident has been modified in the meantime, *then* the proposal is outdated and cannot be accepted.
- **OPT-22** — *Given* the “on-premises” location, *when* the Admin saves an address that resolves to a public address, *then* the API refuses (400); with the “hosted outside the IT estate” location confirmed, it accepts, and the page shows the permanent warning.
- **OPT-24** — *Given* a CI whose description contains “srv-pay-01.example.local, 10.1.2.3”, *when* the assisted CMDB sends it to the model, *then* the request contains neither the host name nor the address, but their tokens, restored in the proposal.
