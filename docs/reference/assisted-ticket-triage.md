# 🔀 Assisted ticket triage

> [Optional feature](optional-features.md) (key `assisted-ticket-triage`,
> shared `features` container). When an incident is entered and each time it is saved,
> S-Aloha suggests its category, its service, its owner group and its impact, with
> their reasons, and reports the open incidents that seem to belong to the same outage.
> No suggestion is applied by itself: the agent decides. Without a language model:
> triage relies on [search](search.md) and on rules. Rule prefix:
> **TRI**. Decision: [ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md).

<sub>[← Optional features](optional-features.md) · [Incident management](practices/incident-management.md) · [Search](search.md) · [Business rules](business-rules.md)</sub>

## 1. Purpose

Reduce the time spent qualifying and routing an incident (categorisation, prioritisation,
assignment, ITIL *Incident management*), and spot early an outage that affects several
users. Triage **proposes**; the decision, and the responsibility, stay with the agent.

What already exists, and that triage does not redo:

| Existing | Rule |
|---|---|
| Priority computed by the impact × urgency matrix | [SOC-16](business-rules.md#6-priorité), [INC-02](practices/incident-management.md) |
| Similar cases, while typing | [RAG-06, RAG-11](search.md) |
| Probable duplicates, merged by the Admin | [ADM-40, ADM-41](administration.md#5-nettoyage-des-doublons) |
| Parent incident and child incidents | [INC-16](practices/incident-management.md) |
| Major incident, declared by a Manager | [INC-13](practices/incident-management.md) |
| SLA at risk | [INC-24](practices/incident-management.md) |
| Escalation to another group, with a reason | [INC-17](practices/incident-management.md) |

Triage suggests the **impact**, never the priority: the priority stays computed by the matrix.

## 2. How it works

```mermaid
sequenceDiagram
    actor Agent
    participant A as API
    participant T as features
    participant E as embeddings
    Agent->>A: types an incident's title
    A->>T: draft + the agent's perimeters (2 s timeout)
    T->>A: similar cases (internal port, in these perimeters)
    T->>E: vector of the draft
    T-->>A: suggestions, reasons, close open incidents
    A-->>Agent: “Suggestions” box
    Agent->>A: saves the incident
    A-)T: “incident created” event (read by the container)
    T->>A: proposals (category, service, group, impact, probable outage)
    Agent->>A: accepts, corrects or rejects
```

## 3. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| TRI-01 | **Scope**: incidents, at creation and as long as they are New or In progress. Service requests are not part of this version (§ 7) | ✅ | |
| TRI-02 | **Two moments**: while **typing**, in the creation form, from 4 characters of title after a short typing pause (like [RAG-11](search.md)), through a call from the API to the container limited to 2 seconds ([OPT-16](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)); after each **save**, through the event feed ([OPT-12](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)), as proposals on the record. A container outage never blocks typing or saving | ✅ | |
| TRI-03 | **Category, service and group by neighbours' vote**: the 10 closest resolved or closed incidents ([RAG-06](search.md), above the [RAG-10](search.md) floor) vote, each for its category (active, [ADM-51](administration.md#6-catégories-paramétrage)), its service (in service in the catalogue) and its owner group (an owner of type AD Group; a neighbour assigned to a person does not vote for the group). A value is suggested only if it gathers at least 3 voters and at least half of the voters, and if it differs from the value entered; two values tied at the top settle nothing, no suggestion. Without the embeddings service, the neighbours come from words alone ([RAG-02](search.md)), and the reason says so | ✅ | |
| TRI-04 | **Impact**: the higher of the two following values is suggested, if it differs from the value entered. Criticality of the **service**: High → High, Medium → Medium, Low → Low. Criticality of a **linked CI** ([CFG-43](practices/service-configuration-management.md)): Vital or Major → High, Standard → Medium, Minor → Low. A **probable outage** (TRI-07) suggests High. The priority follows the matrix, if the agent accepts. The reason names the service, shared by the whole organisation; a CI is cited without being named (“linked CI with criticality Vital”, TRI-11) | ✅ | |
| TRI-05 | **Correlation by rules**: two open incidents (New, In progress, On hold) of one perimeter are **probably linked** if they carry the same service or are linked to the same CI, and were created less than 60 minutes apart (`Triage:CorrelationWindowMinutes`) | ✅ | |
| TRI-06 | **Correlation by meaning**: for triage, the `features` container keeps its **own index of open incidents** (title and description, 2,000 characters at most, vectors from the embeddings service), in memory, rebuilt at its startup from the API and kept up to date by the event feed; a resolved, closed or deleted incident leaves it. Two open incidents of one perimeter, created within the same window as TRI-05, are probably linked if their cosine similarity reaches the threshold (`Triage:CorrelationMinSimilarity`, 0.60, calibrated: TRI-12). This index **never** serves search or similar cases: the search index still only contains validated content ([RAG-01](search.md)). Without the embeddings service, only TRI-05 applies | ✅ | |
| TRI-07 | **Probable outage**: at least 3 probably linked incidents (`Triage:OutageThreshold`), through TRI-05 or TRI-06, form a probable outage: incidents linked step by step, from the oldest to the most recent. Each record of the group shows a banner (“4 open incidents on Email since 09:12”) that proposes to **attach them to a parent** (the oldest of the group, or its parent if it has one, [INC-16](practices/incident-management.md)); to the perimeter's Managers, it also proposes to **declare the parent major** ([INC-13](practices/incident-management.md)). The perimeter's managers receive a notification ([SOC-21](business-rules.md#8-notifications)) when the group forms, only once per group. The container, which computes the group, reports it to the API (`POST /internal/outages`, § 5); the API keeps it, checks its rules, notifies and serves the banner, even with the container stopped (decision of 2026-11-23) | ✅ | |
| TRI-08 | **Reasons**: each suggestion says why, in plain words, and cites its visible sources: “7 of the 10 closest resolved incidents have the category Mail”, “service Mail, criticality High”, “4 open incidents on the service Mail”, “by words only” | ✅ | |
| TRI-09 | **Decision** ([OPT-15](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)): the agent accepts, corrects or rejects. While typing, accepting fills in the form's field; the save then carries the suggestions kept, for the audit log's origin ([OPT-08](optional-features.md#2-activation)) and the measure (TRI-10). On a record, accepting a **group** changes the owner: it is an escalation ([INC-17](practices/incident-management.md)), whose reason is prefilled (“Assisted triage: 7 of the 10 closest resolved incidents were handled by GRP-NETWORK”), editable. Attaching to a parent and declaring major follow their own rules | ✅ | |
| TRI-10 | **Measure**: for each field, over 30 and 90 days, the share of suggestions accepted, corrected (another value kept), rejected and left (no decision before the incident leaves “New”); shown in Administration › Optional features › Assisted triage. A field whose suggestions are mostly corrected is turned off (TRI-13) | ✅ | |
| TRI-11 | **Visibility**: while typing, the neighbours and the close incidents are searched in the agent's visible perimeters; in the background, in the incident's perimeter ([OPT-13](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)). A probable outage never groups two perimeters. A user only sees the suggestions of an incident they see, and the reasons only cite what they see | ✅ | |
| TRI-12 | **Calibration**: before the stable version, a fictitious test set of at least 30 incidents, including multi-incident outages and isolated incidents, measures the precision of the vote (TRI-03) and of the correlation (TRI-06); the similarity threshold and the number of neighbours are set from the measure, recorded here (same approach as [RAG-10](search.md)). **Measure of 2026-11-23** (demo stack, bge-m3; fictitious set `demo/donnees/tri-assiste.json`: 32 resolved incidents, 30 trials worded differently, 8 open incidents including an outage of 4; script `demo/donnees/calibrer-tri.py`): vote right at 87% for 5 neighbours (coverage 77%), **95 to 96% for 10** (coverage 73 to 77%), 100% for 15 (coverage 53 to 57%): **10 neighbours**. Similarity between incidents of the same outage from 0.56 to 0.74, between unrelated incidents up to 0.56 (open) and 0.67 (resolved, different themes); at 0.60, 4 outage pairs out of 6, no pair of unrelated open incidents, 5 resolved pairs out of 384; at 0.55, the 6 pairs but 22 false links: **0.60 kept**, the step-by-step links, the window and the rules catching the missed pairs. Synthetic data, measured on the French set: to be measured again on the English set and on real data after the first stable version | ✅ | |
| TRI-13 | **Settings** (Admin): number of neighbours (5 to 20, 10), minimum voters (2 to 10, 3), minimum share (50 to 100%, 50), correlation window (15 to 240 minutes, 60), probable outage threshold (2 to 20, 3), similarity threshold (0.40 to 0.95), and each suggestion (category, service, group, impact, probable outage) can be turned on separately | ✅ | |
| TRI-15 | **Measure read by the managers** (decided on 2026-12-05): the TRI-10 measure, over the chosen period and in the perimeters they manage, in reporting ([REP-70](reporting.md#10-assisted-features)); the Admin keeps in Administration the measure of the whole installation over 30 and 90 days | ✅ | |
| TRI-14 | **Retention**: that of the proposals ([OPT-17](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)); the index of open incidents only exists in the container's memory | ✅ (a closed probable outage is purged like a decided proposal, at 13 months) | |

## 4. Interface

| Place | Content | Status |
|---|---|---|
| Incident creation form | “**Suggestions**” box under the similar cases: one line per field (“Category: Email — 7 of the 10 closest incidents”), an “Apply” button, which fills in the form's field (a group as an owner of type group); a suggestion already carried by the form is no longer offered; close open incidents, if any, as links. Nothing is shown with triage turned off, the container stopped or slow (`modules/incident-management/TriageSuggestions.jsx`, `createExtras` extension point of the creation form) | ✅ |
| Incident record, Information tab | The same box as long as the incident is New or In progress: one line per field, readable value, reason and sources; accept, correct (another value), reject; an accepted group is saved as an escalation with the prefilled reason (TRI-09); an outdated proposal no longer applies. “**Probable outage**” banner (TRI-07): “4 open incidents on Email since 09:12”, members, “Attach to INC-…” (the proposed parent, INC-16), “Declare INC-… major” for a manager (INC-13) | ✅ |
| Reporting › Assisted features (managers) | Measure per field over the period and the managed perimeters (TRI-15, REP-70) | ✅ |
| History tab | Origin “Assisted ticket triage” of the accepted changes ([OPT-08](optional-features.md#2-activation)) | ✅ |
| Administration › Optional features › Assisted triage | Settings (TRI-13): each number within its bounds, each suggestion can be turned on, saved and traced; measure (TRI-10) per field over 30 and 90 days, a mostly corrected field flagged; triage turned on only (`core/pages/admin/TriageSettings.jsx`). State of the index of open incidents (number, last catch-up), returned by the container's health check (`status`) | ✅ |

## 5. API

| Route | Policy | Role |
|---|---|---|
| `POST /api/triage/suggest` (title, description, service, linked CIs, category, impact, owner entered) | User, triage turned on (404 otherwise) | Suggestions while typing (TRI-02), forwarded to the container within 2 seconds (OPT-16) with the agent's visible perimeters (all for the Admin, TRI-11): `{ "suggestions": [{ "field", "value", "label", "reasons", "cited" }], "related": [{ "id", "reference", "title", "status" }] }`; `label`: a service's name rather than its identifier; `cited` and `related` (close open incidents) only keep what the agent sees. Title under 4 characters, failure, timeout or container absent: empty response, never an error |
| `GET /api/incidents/{id}/triage` | User, incident visible (404 otherwise), triage turned on (404 otherwise, OPT-04) | The incident's probable outage, for the banner of its record (TRI-07): `{ "outage": { "id", "since", "count", "basis", "service", "reasons", "members", "parent", "canDeclareMajor" } }` or `{ "outage": null }`; `since`: creation of the oldest open incident of the group; `members`: those the user sees; `parent`: the oldest, or its parent (INC-16); `canDeclareMajor`: manager of the perimeter and parent not yet major (INC-13). The proposals: `GET /api/incidents/{id}/proposals` (OPT-15) |
| Decision | — | Shared proposal routes ([OPT-15](optional-features.md#6-api)) |
| `GET`, `PUT /api/admin/features/assisted-ticket-triage/settings` | Admin | Settings (TRI-13): `neighbours`, `minVoters`, `minSharePercent`, `correlationWindowMinutes`, `outageThreshold`, `correlationMinSimilarity`, and `suggestCategory`, `suggestService`, `suggestGroup`, `suggestImpact`, `suggestOutage`; default values as long as the Admin has set nothing; out of bounds: 400; each changed setting traced in the audit log (OPT-07) |
| `GET /api/admin/triage/metrics` | Admin, triage turned on (404 otherwise) | Measure (TRI-10): `{ "windows": [{ "days": 30 | 90, "fields": [{ "field", "label", "decided", "accepted", "corrected", "rejected", "left", "pending", "acceptedShare", "correctedShare", "rejectedShare", "leftShare" }] }] }`; left: expired, or without a decision when the incident has left “New”; pending (`pending`): incident still New, outside the shares; the suggestions applied while typing count as accepted |
| `POST /api/incidents` with the `X-S-Aloha-Suggestions` header | User | Suggestions applied while typing (TRI-09): `[{ "feature", "field", "value" }]` as URL-encoded JSON, 10 at most; each one still carried by the incident becomes an accepted proposal and an audit log line of origin “Assisted ticket triage” (OPT-08); changed value, triage turned off or unreadable header: ignored |
| `GET /internal/features/assisted-ticket-triage/settings` | `features` container token, internal port, triage turned on (403 otherwise) | Triage settings, read by the container (TRI-13) |
| `GET /internal/incidents/{id}` | `features` container token, internal port, triage turned on (403 otherwise) | An incident in its public view, and the identifiers of the CIs linked to it, in either direction (OPT-13, TRI-04): `{ "incident", "configurationItemIds" }`; 404 if it does not exist |
| `POST /internal/search/similar` (title, description, perimeters, excluded incident, number: 10 by default, 20 at most) | `features` container token, internal port, triage turned on | Neighbours of the vote (TRI-03): the closest resolved or closed incidents, through the similar cases search (RAG-06, RAG-10 floor), in the given perimeters only, those of the agent while typing and that of the incident in the background (TRI-11); `{ "semantic", "neighbours": [{ "score", "lexical", "semantic", "incident" }] }`, where `semantic` false signals words alone (RAG-02). Title and perimeters required (400) |
| `GET /internal/configuration-items?ids=<50 at most>`, `GET /internal/services` | `features` container token, internal port, triage or assisted CMDB turned on | CIs and services in their public view: criticality (TRI-04), status of a voted service (TRI-03) |
| `GET /internal/categories?practice=incident` | `features` container token, internal port, triage turned on | Categories in their public view: a neighbour only votes for an active category (TRI-03, ADM-51) |
| `GET /internal/incidents/open?after=<identifier>&limit=<500 at most>` | `features` container token, internal port, triage turned on | Open incidents (New, In progress, On hold) by increasing identifier, with their linked CIs, to rebuild the container's own index (TRI-06): `{ "items": [{ "incident", "configurationItemIds" }], "next" }`, `next` null on the last page |
| `POST /internal/outages` (feature, members, link: `service`, `ci` or `meaning`, service, reason, `closed`) | `features` container token, internal port, triage turned on (403 otherwise) | Report of a probable outage (TRI-07): a group that shares an incident with an open group updates it (200), two groups that join become one, otherwise it forms (201) and the perimeter's managers are notified, once. Incidents that are not open are left out; below two open ones, or on `closed`, the group closes. Two perimeters: 400 (TRI-11) |
| `POST /triage/suggest` (draft and the agent's perimeters), `GET /health` (`features` container) | Container token | Called by the API (OPT-16, OPT-01): suggestions for the draft (vote in the given perimeters, impact, probable outage if the close open incidents reach it with the draft) and close open incidents from the index (TRI-05, TRI-06), 5 at most |

## 6. Acceptance scenarios

- **TRI-02** — *Given* the `features` container stopped, *when* an agent creates an incident, *then* the form shows no suggestion, the incident is saved, and when the container restarts its proposals appear on the record.
- **TRI-03** — *Given* 10 close resolved incidents, 7 of them in the Email category and 3 in Network, *when* an agent types “Outlook no longer receives emails”, *then* triage suggests “Email — 7 of the 10 closest incidents”; with only 2 voters, it suggests nothing.
- **TRI-05** — *Given* three open incidents on the Email service created within 20 minutes in the Headquarters perimeter, *then* each shows the “Probable outage” banner and the Headquarters managers receive a notification, only one; a fourth incident of the same service in the Factory perimeter does not join the group.
- **TRI-06** — *Given* two open incidents “VPN unreachable from the Lyon site” and “cannot connect to the VPN”, with no service in common, *when* their similarity goes above the threshold, *then* they are probably linked; *when* one is resolved, *then* it leaves the container's index, and search never served it while it was open.
- **TRI-09** — *Given* a suggestion of group GRP-NETWORK on an incident assigned to GRP-SUPPORT, *when* the agent accepts it, *then* the escalation is traced with the prefilled reason and the origin “Assisted ticket triage”.
- **TRI-11** — *Given* an agent of the Factory perimeter only, *when* they enter an incident, *then* no neighbour or reason cites an incident of Headquarters.

## 7. Outside this version

- **Service requests**: suggesting the catalogue template and the group of a request
  requires indexing the fulfilled requests, which search does not do
  ([search § 2](search.md#2-indexed-content)); to be specified.
- **Language model** (extracting the service or the CI concerned from free text):
  considered only if the TRI-10 measure shows a gap that the neighbours do not fill;
  a new decision.
- **Applying without a human decision**: never ([ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md)).
