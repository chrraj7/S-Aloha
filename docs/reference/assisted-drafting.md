# ✍️ Assisted drafting

> [Optional feature](optional-features.md) (key `assisted-drafting`,
> shared `features` container). On a user's request, a language model, on-premises
> or hosted as the Admin chooses, prepares a **draft**: the knowledge article of a
> resolved incident, the review of a major incident. The draft is a proposal: it is
> reviewed, edited, then accepted or discarded; its dates, references and numbers are
> checked by computation. Rule prefix: **RED**. Decision:
> [ADR-0030](../decisions/adr-0030-assisted-drafting.md).

<sub>[← Optional features](optional-features.md) · [Knowledge management](practices/knowledge-management.md) · [Incident management](practices/incident-management.md) · [Problem management](practices/problem-management.md)</sub>

## 1. Purpose

A resolved incident often holds the solution to a problem that will come back, but the article
does not get written: the technician is already on the next ticket. After a major incident, the
review is pieced together by hand from the history. Assisted drafting prepares these two
texts; a person reviews them and remains their author.

What already exists, and that it does not redo:

| Existing | Rule |
|---|---|
| Known error article created from a problem, by copying the fields | [KB-12](practices/knowledge-management.md) |
| Submission of a draft, four eyes at publication | [KB-21, KB-16](practices/knowledge-management.md) |
| A resolved major incident only linked to a problem, where the review takes place | [INC-15](practices/incident-management.md) |
| Similar cases and search over validated content | [RAG-05, RAG-06](search.md) |
| Free discussion about the tickets, with everyone's assistant | [MCP server](mcp-server.md) |

## 2. How it works

```mermaid
sequenceDiagram
    actor U as User
    participant A as API
    participant K as features
    participant L as Language model
    U->>A: “Prepare a draft” (task, record)
    A-)K: “draft requested” event
    K->>A: sources, in the user's perimeters (internal port)
    K->>K: pseudonymisation
    K->>L: the task's prompt, expected JSON schema
    L-->>K: response
    K->>K: schema, facts checked, tokens restored
    K->>A: proposal (draft), call trace
    A-->>U: draft on the record
    U->>A: reviews, edits, accepts or discards
```

A request is queued in the container (`AssistedDrafting/`). It reads the task's sources
with the perimeters of the requesting user (OPT-13), pseudonymises them (OPT-24),
calls the model with the versioned instructions and the task's schema, then checks the
response: schema (OPT-25), facts (RED-07), visibility (RED-08). A conforming draft is
submitted as a proposal (OPT-14), visible to its requester only (RED-09); otherwise, a second
attempt, then failure with its reason.

## 3. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| RED-01 | **Tasks**: **Article** — from a Resolved or Closed incident whose resolution is filled in, a knowledge article draft; **Major incident review** — from a problem linked to at least one major incident ([INC-15](practices/incident-management.md)), a description of the problem in four parts: symptoms and impact, timeline, recovery, leads for the analysis. Each task is turned on separately (RED-13) | ✅ (API: eligibility and rights, step 1; container: both tasks, step 2; review with the four headings “### Symptoms and impact”, “### Timeline”, “### Recovery”, “### Leads for the analysis”, in that order) | 3 |
| RED-02 | **On request**: a draft comes from a click, never automatically. On an incident eligible for the Article task and without a linked article, a **prompt** offers it (“This resolved incident has no article: prepare a draft?”); it is computed without the model | ✅ (interface, step 3: “Knowledge” box of the incident record, prompt computed without the model, `core/components/AssistedDraft.jsx`) | 3 |
| RED-03 | **Rights**: Article, any user who sees the incident; Review, a user who can modify the problem ([PER-06](perimeters.md)). The sources are read in the **perimeters of the requesting user** ([OPT-13](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)): a child incident, a CI or a comment they do not see does not enter the sources; the draft is therefore visible, and decided, only by them (RED-09) | ✅ (API, step 1: rights of the request, sources read with the requester's rights kept with the request; container, step 2: only the major incidents and the children they see) | 3 |
| RED-04 | **Request**: Requested, In progress, Done or Failed (reason shown); only one open request per task and per record (409), 20 requests per user and per hour at most (RED-13 setting; 429); without a report from the container within the set delay (10 minutes by default, RED-13), failed. The draft arrives **whole**, never as a partial stream. In the model's queue ([OPT-28](optional-features.md#4-connecteur-de-modèle-de-langage)), a request goes before the next batch of a background analysis | ✅ (API, step 1: states, 409, 429, delay; container, step 2: priority over the batches of a background analysis; display of the reason, step 3) | 3 |
| RED-05 | **Data sent**, pseudonymised ([OPT-24](optional-features.md#4-connecteur-de-modèle-de-langage)): Article — title, description, resolution and resolution code, category, service, the last 20 comments, public ones and work notes ([SOC-24](business-rules.md)), 1,000 characters each, 8,000 in all; Review — for each linked major incident: title, description, impact, service, resolution, **timeline** taken from the audit log (creation, major declaration, changes of owner and status, attachment of children, resolution, with their dates in the `DD/MM/YYYY HH:mm` format, in the organisation's time zone, named, [ORG-12](organisation.md)), child incidents (number and services), comments (same bounds). No attachment and no secret | ✅ (container, step 2: 10 major incidents and 20 children read per incident at most; description and resolution cut at 4,000 characters; the people named by the record and the comments' authors pseudonymised as accounts; the date a child was attached is that of the “parent incident” line of its history, traced by [INC-16](practices/incident-management.md) since #539) | 3 |
| RED-06 | **Validated output** ([OPT-25](optional-features.md#4-connecteur-de-modèle-de-langage)) against the task's schema; draft written in **English** (British spelling, English edition), dates and times written `DD/MM/YYYY HH:mm` (the organisation's time). Article: type (list of [KB-01](practices/knowledge-management.md)), title (200), summary (500), Markdown content ([KB-10](practices/knowledge-management.md), 8,000), keywords (10 at most), cited references. Review: the review text in Markdown (8,000) with the four parts of RED-01, cited references. Non-conforming: discarded, counted, tried again once | ✅ (container, step 2; keywords of 40 characters each, 300 in all) | 3 |
| RED-07 | **Facts checked**: in the draft, every **reference** (`INC-…`, `PRB-…`, `CHG-…`…), every **date** and every **time** (to the minute, in the organisation's time zone, [ORG-10](organisation.md)), every **number** of two digits or more and every pseudonymisation **token** must appear in the sources sent. A date or a time written in another form (“7 December”, “around 9 am”) counts as missing. Otherwise the draft is discarded and counted (“fact missing from the sources”), tried again once. This check does not say that a text is right: a cause or a diagnosis without a figure is left to the review. If the calibration (RED-12) wrongly discards more than 10% of the drafts for a number, the number rule is relaxed, and the new rule is recorded here | ✅ (container, step 2: listed references included; a “DD/MM/YYYY” date followed by a time, with or without “at” between them, is compared as a whole; a colon after the time is not taken for seconds; a fact is searched as a whole in the sources, “8:47” is not in “08:47”; a day, a month or an hour with one digit (“8/12/2026”, “9:12”), “9 o'clock”, “9 hours” and every occurrence of another form are checked, another form being admitted only if the sources write it that way, word for word, #540; the number rule remains to be measured at calibration, RED-12) | 3 |
| RED-08 | **Visibility of an article**: once published, it is read by the whole organisation ([PER-05](perimeters.md)) whereas the incident was only read within its perimeter. In an article draft, **accounts and emails are never restored** (“the user”, “the technician”); the host names, addresses and serial numbers restored are **flagged** for the review (“This draft quotes 2 host names of the Factory perimeter; once published, the article will be read by the whole organisation”), as is a draft that relies on work notes (“This draft relies on work notes; once published, the article will be read by the whole organisation”) | ✅ (container, step 2: accounts and emails replaced by “the user” and “their email address”, warnings in the reasons, perimeter named; a declared account is only replaced whole, never inside a word (“Administrator” stays intact), and a name of the `firstname.lastname` form from the sources that the directory knows is declared as an account instead of being taken for a host name; directory unreachable: the article does not go to the model and the request becomes Failed, to be redone (maintainer's decision of 2026-12-09), #541; interface, step 3: shown above the review) | 3 |
| RED-09 | **Review and decision** ([OPT-15](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)): only the **requester** sees their draft and decides it; the sources and the draft side by side, the draft editable. Article: “Create the article draft” creates an article in **Draft** status, linked to the incident ([SOC-12](business-rules.md), [RAG-09](search.md)). Review: the proposal carries the review text; “Fill in the description” fills in the problem's description if it is empty, otherwise adds it below under the heading “Major incident review”, by modifying the problem (`X-S-Aloha-Proposal` header), the current description shown. Text kept as is: **accepted**; edited: **corrected**; “Discard”: **rejected**; “Redo”: rejected, then a new request. A draft is **never recomputed**: if the record has changed since the request (automatic closure of an incident, [INC-10](practices/incident-management.md), included), the review says so (“The record has changed since this draft”) and offers “Redo”; it remains acceptable | ✅ (API, step 1; interface, step 3: side-by-side review, “Create the article draft”, “Fill in the description”, “Redo”, “Discard”) | 3 |
| RED-10 | **Author and origin**: the assistance is not a writer. The article's creator, or the author of the problem's modification, is the user who accepts; the four eyes of [KB-16](practices/knowledge-management.md) apply without exception; the audit log carries the origin “Assisted drafting” ([OPT-08](optional-features.md#2-activation)) | ✅ | 3 |
| RED-11 | **Measure**: per task, over 30 and 90 days, the share of drafts accepted as they are, corrected (with the average share of the text edited), rejected and expired; the drafts discarded by the validation (schema, facts); the duration of the requests; for articles, the share published within 30 days. Administration › Optional features › Assisted drafting; the managers read it in reporting for their perimeters ([REP-70](reporting.md#10-assisted-features), like TRI-15 and CMA-13) | ✅ (step 4: `GET /api/admin/assisted-drafting/metrics`; edited share = edit distance on the words, relative to the longer of the two texts; publication = first published version of the article, KB-15, within 30 days after acceptance; managers' reporting, REP-70; usual duration, median over 30 days, returned by `GET /api/assisted-drafting/settings`) | 3 |
| RED-12 | **Calibration**: a fictitious set (`demo/donnees/redaction-assistee.json`) of 30 resolved incidents, with their resolution and their comments, and of 6 major incidents, with their timeline, carries the **expected facts** of each one. Measure, per task, on at least one model that can run on-premises: share of drafts that conform and have no fact missing from the sources (RED-07), share covering at least 80% of the expected facts, review score on 10 drafts; recorded here before activation. A task under 70% is turned off by default ([CMA-11](assisted-cmdb.md#3-rules)) | 🔜 (step 4: fictitious set `demo/donnees/redaction-assistee.json` and measure ready, `tests/SAloha.Features.Tests/DraftingCalibrationTests.cs`; **measured on 2026-12-11** on qwen2.5:7b, run on-premises, on the French set: article, 29 drafts conforming and without a missing fact out of 30 (96%), 27 covering at least 80% of the expected facts (90%), 1 draft discarded for a missing fact; major incident review, 6 out of 6 (100%) and 6 out of 6 (100%), 1 draft discarded for its form then successful at the second attempt; both tasks above 70% stay offered by default; the RED-07 number rule discards 3% of the drafts, under 10%: it stays as it is; a first measure the same day wrongly gave the articles 23% coverage, the JSON draft being read with its accents escaped, corrected in the measure; left: the review score on 10 drafts, by the maintainer, and a new measure on the English set) | 3 |
| RED-13 | **Settings** (Admin): tasks offered, bounds of the sources (comments, characters), requests per user and per hour (20 by default), delay of a request (10 minutes by default); traced in the audit log ([OPT-07](optional-features.md#2-activation)) | ✅ (API, step 1: settings, bounds and traceability; interface, step 3: Administration › Optional features › Assisted drafting) | 3 |
| RED-14 | **Retention**: that of the proposals ([OPT-17](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)); a request is kept 90 days; each call to the model is traced without the prompt or the response in clear text ([OPT-27](optional-features.md#4-connecteur-de-modèle-de-langage)) | ✅ (API, step 1: requests kept 90 days, deleted with their record; container: each call traced by the connector, OPT-27) | 3 |

## 4. Interface

The side-by-side review fits in a frame the height of the screen: the sources and the draft
each scroll in their own.

| Place | Content | Status |
|---|---|---|
| Incident record (Resolved, Closed) | “Knowledge” box: the RED-02 prompt, or the linked articles; “Prepare a draft” (“Assisted” badge) | ✅ (the task offered by the Admin, assisted drafting turned on) |
| Problem record linked to a major incident | “Prepare the major incident review” (“Assisted” badge), for whoever can modify the problem | ✅ (linked incidents read to know whether one is major, 10 at most) |
| Request in progress (both records) | “Preparing…”, with the usual duration; you can leave the page, the draft waits on the record; Failed: the reason and “Try again” | ✅ (request read again every 3 seconds; usual duration: median of the requests finished over 30 days, step 4) |
| Review (the requester only) | Sources on the left (read-only), draft on the right (editable, Markdown preview), RED-08 warnings and “The record has changed since this draft” above; “Create the article draft” or “Fill in the description”, “Redo”, “Discard” | ✅ (opened by “Review the draft”; two panes that each scroll, one under the other on a narrow screen) |
| Assistance › Assisted drafting | Settings and measure (`/admin/features#assisted-drafting`, Admin) | ✅ (settings; measure, step 4) |
| Administration › Optional features › Assisted drafting | Settings (RED-13), measure (RED-11) | ✅ (`AssistedDraftingSettings`: settings; measure, step 4, a mostly rejected task flagged) |

## 5. API

| Route | Policy | Role |
|---|---|---|
| `POST /api/assisted-drafting/requests` (`task`: `article` or `review`, type and identifier of the record) | User, feature turned on (404 otherwise) | Request (RED-02, RED-04): 202 and its identifier; 403 without the RED-03 right; 409 request already open; 429 beyond the limit |
| `GET /api/assisted-drafting/requests/{id}` | The requester | State of the request, failure reason, identifier of the proposal once Done |
| `GET /api/assisted-drafting/requests?targetType=…&targetId=…` | User | Their requests on a record, the most recent first (10): the “Preparing…” state is found again when coming back to the record |
| `GET /api/assisted-drafting/settings` | User | The tasks the Admin offers (RED-13) |
| `GET /api/<practice>/{id}/proposals` | User | The record's proposals (existing, OPT-15); a draft, for its requester only (RED-09) |
| `POST /api/assisted-drafting/proposals/{id}/article` (`type`, `title`, `summary`, `content`, `keywords`, as accepted) | The requester, who sees the incident | Creates the article in Draft, in the incident's perimeter and linked to it (RED-09), through the rules of any creation; accepted or corrected according to the gap with the draft. An article draft is not accepted through `PUT /api/incidents/{id}` (400) |
| `PUT /api/problems/{id}` with `X-S-Aloha-Proposal` | Right to modify the problem | Accepts the review (RED-09, OPT-15) |
| `POST /api/<practice>/{id}/proposals/{proposal}/reject` | User | Discard (existing, OPT-15) |
| `GET /api/admin/assisted-drafting/metrics` | Admin | Measure (RED-11) |
| `GET /internal/assisted-drafting/requests/{id}` | Container token, internal port | The open request (task, record, its perimeter named for RED-08, date), the organisation's time zone (RED-05) and the bounds of the sources (RED-13); finished: 409 |
| `GET /internal/assisted-drafting/requests/{id}/records/{type}/{recordId}`, `…/comments`, `…/history` | Container token, internal port | The sources of an open request, with the requester's rights kept with the request (RED-03, OPT-13): an incident (public view, its visible child incidents) or a problem, and their visible links; their comments (public ones, and work notes if the requester has the right, SOC-24); their timeline (audit log, from the oldest to the most recent). A record the requester does not see: 404 |
| `POST /internal/assisted-drafting/requests/{id}/accounts` (`names`) | Container token, internal port | RED-08: among 50 names of the `firstname.lastname` form found in the sources of an open request, those that are directory accounts (`Ldap:UserFilter` filter, read by the service account), in the spelling received; a name of another form is ignored; more than 50: 400; directory unreachable: 503; finished request: 409 |
| `POST /internal/proposals` with `requestId` | Container token, internal port | Submits the draft of an open request, of the same task and on the same record (OPT-14): it carries the requester, and finishes the request |
| `POST /internal/assisted-drafting/requests/{id}` (`status`, `reason`, `discardedSchema`, `discardedFacts`) | Container token, internal port | Report of the request: In progress (keeps it alive), Failed and reason, drafts discarded by the validation (RED-11); Done only once the draft has been submitted |

## 6. Acceptance scenarios

- **RED-02** — *Given* a Resolved incident with a resolution and without a linked article, *when* its record is opened, *then* the “prepare a draft” prompt is shown, and no call to the model has taken place.
- **RED-03** — *Given* a major incident of the Headquarters perimeter one of whose child incidents is in the Factory perimeter, *when* a manager of Headquarters only requests the review, *then* the draft does not cite the Factory child.
- **RED-07** — *Given* a model that answers with a recovery time missing from the history, *when* the container checks the response, *then* the draft is discarded, counted as “fact missing from the sources”, and a second attempt is made.
- **RED-07** — *Given* a draft that writes “restored around 9 am”, *when* the container checks the response, *then* the time counts as missing from the sources and the draft is discarded.
- **RED-09** — *Given* an article draft requested by A on an incident that B also sees, *when* B opens the record, *then* B does not see the draft; *when* the incident is closed automatically before A reviews it, *then* the draft is not recomputed, A reads “The record has changed since this draft” and can still accept it.
- **RED-08** — *Given* an incident one of whose comments cites the user's email, *when* the article draft is ready, *then* it contains neither this email nor the account name.
- **RED-10** — *Given* a manager who accepts an article draft without any other writer, *when* they want to publish it, *then* publication is refused to them (KB-16), as for an article they would have written alone.
- **OPT-04** — *Given* the feature turned off, *when* a resolved incident is opened, *then* there is neither prompt nor button, and `POST /api/assisted-drafting/requests` answers 404.
