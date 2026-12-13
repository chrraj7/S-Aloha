# 2026-12-08 — Assisted drafting, container side (F17, step 2)

<sub>[← Archives](../readme.md)</sub>

- **What**: `features/SAloha.Features/AssistedDrafting/` — the feature `assisted-drafting`
  declared by the health check, and read from the feed (`drafting.requested`). A Requested request
  is taken (Running), its task read again against the Admin's settings, its sources read with the
  requester's rights (`DraftingSources`). Article: the incident, its resolution and its latest
  comments, each bounded and bounded in total, work notes marked. Review: each linked and visible
  major incident, its timeline drawn from the audit log (creation, major
  declaration, owner, statuses, resolution, attaching of children), dated `JJ/MM/AAAA HH:mm`
  in the organisation's time zone, named, and its visible children. The people named by the
  record and the authors of the comments are declared to the pseudonymiser as accounts. The
  model receives the versioned instructions of the task (`DraftingTasks`, version 1) and its schema.
  The output is checked: form (title and content not empty, keywords; review with the four
  subheadings in order), then facts (`Facts`, RED-07: references, dates, times to the minute,
  numbers of two digits or more, present in the sources; other date forms refused).
  An article draft keeps its accounts and emails as tokens, replaced by
  “the user” and “their email address”, and carries its warnings in its reasons.
  The drop (`POST /internal/proposals` with `requestId`) ends the request; the next
  report gives the drafts discarded by form and by facts. Connector: `ModelGate`
  replaces the semaphore; one request at a time, those a user waits for before the next
  batches of a background analysis. Departure from the facts counted separately (`RejectedFacts`). The API
  also returns the name of the request's perimeter (warnings of RED-08).
- **Why**: second step of workstream F17 ([ADR-0030](../../decisions/adr-0030-assisted-drafting.md)).
- **Incident**: the merge of the first step (#534, a2db01b) arrived on `main` without a
  body or `Signed-off-by`. The message of the squash merge came from a file that a refused
  command had not created. The content is that of the PR (26 files, compared); `main` is not
  rewritten (ADR-0010): the DCO job of `main` is red on this single commit, noted here.
- **Trials**: `tests/SAloha.Features.Tests/AssistedDraftingTests.cs` — facts (present; time
  absent, “vers 9 h”, “le 7 décembre”, ISO date, reference, number, to the minute;
  token that is not a number); sources of an article (bounds, order, work notes,
  pseudonymisation of people, emails, hosts and addresses); timeline of a review
  in Paris time, children and attachments; reading of an article (neutral accounts, host
  flagged with the perimeter, work notes, records cited); form of the review; priority and
  cancellation in `ModelGate`; end to end: article dropped after a first draft
  discarded for a missing time, review reduced to the visible major ones then failed after two
  missing facts, model down. `ContainerHostTests` (assisted drafting declared).
  The API's `AssistedDraftingTests` (name of the perimeter). All the suites of the container and of
  the API.
- **Files**: `features/SAloha.Features/AssistedDrafting/` (`AssistedDrafting.cs`,
  `DraftingSources.cs`, `DraftingTasks.cs`, `Facts.cs`), `LanguageModel/ModelGate.cs`,
  `LanguageModel/LanguageModelClient.cs`, `LanguageModel/Pseudonymizer.cs`, `Host/ApiClient.cs`,
  `Host/ContainerHost.cs`, `backend/Core/Features/AssistedDrafting.cs`, their tests
- **Documentation**: `docs/reference/assisted-drafting.md` (RED-01, RED-03 to RED-07, RED-14 ✅;
  RED-08 container side), `docs/reference/optional-features.md` (OPT-28, connector),
  `docs/reference/architecture.md`, `docs/reference/practices/readme.md` (480 ✅, 6 🔜),
  `docs/action-plan.md`, changelog note
- **Commit**: F17 step 2 (#535)
