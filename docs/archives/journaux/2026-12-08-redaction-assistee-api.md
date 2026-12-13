# 2026-12-08 — Assisted drafting, API side (F17, step 1)

<sub>[← Archives](../readme.md)</sub>

- **What**: feature `assisted-drafting` in the catalogue (mandatory dependency: the language
  model, OPT-03); draft requests (`AssistedDraftingRequests`, RED-04) through
  `POST /api/assisted-drafting/requests`: article from a Resolved or Closed incident whose
  resolution is filled in, for whoever sees the incident; review from a problem linked to a
  visible major incident, for whoever can modify it (RED-01, RED-03). Only one open request
  per task and per record (filtered unique index, 409), a limit per user and per hour (429),
  failure without a report within the timeout; event `drafting.requested` in the feed. The request keeps
  the account, the groups and the roles per perimeter of the requester: the container reads the request,
  then the record (incident with its visible children, or problem), its links, its comments
  (work notes according to SOC-24) and its timeline with these rights, on the internal port. The
  draft is dropped through `POST /internal/proposals` with `requestId`: it carries the requester, the only one
  to see it, dismiss it or accept it, and ends the request. Fields `article` (incident, JSON of the
  type, title, summary, content and keywords) and `description` (problem); `Proposals.After`
  becomes `text`. Accepting an article: `POST /api/assisted-drafting/proposals/{id}/article`,
  through the common creation of articles (Draft, perimeter of the incident, link to it);
  accepting a review: `PUT /api/problems/{id}` with `X-S-Aloha-Proposal`, accepted if the
  description equals the review alone or the old description followed by the review under
  “## Revue de l'incident majeur”. A draft is never stale: the list of proposals
  flags it as `changed` when the record has changed since the request. Origin “Assisted drafting”
  in the log. Admin settings (RED-13); requests purged at 90 days and deleted with their
  record (RED-14). Interface: the “Assisted triage suggestions” panel of the incident record ignores
  drafts, which will have their own review (step 3): without it, a dropped draft would
  appear there with an “Apply” that is refused.
- **Why**: first step of workstream F17 ([ADR-0030](../../decisions/adr-0030-assisted-drafting.md)),
  started without waiting for the launch on the maintainer's decision of the evening of 2026-12-07.
- **Choices**: the sources are read with the rights kept at the request, and not through
  perimeters passed as parameters, so that work notes follow the same rule as
  the public API (reporter, owner, manager). The rule on notes is now
  shared (`CommentsController.NotesAllowed`). The bounds of the settings, which the specification did not
  set, are recorded in RED-13.
- **Trials**: `AssistedDraftingTests` (9 tests: off = absent; request, 409, 404 out of
  perimeter, incident open or without a resolution, feed; limit per hour, timeout exceeded, task
  withdrawn, bounds and traceability of the settings; work notes read by the manager and not
  by the reporter, finished request closed to reads; review refused to the agent, child of another
  perimeter absent, seen by the Admin; article draft hidden from others, accepted despite a
  closure, article linked and recorded, publication refused to the only author; modified draft
  counted as corrected; review accepted under its subheading, rejected then requested again; purge at 90 days
  and deletion with the record); `OptionalFeaturesTests` (catalogue, OPT-03 for assisted
  drafting); the whole API suite; `Proposals.test.jsx` (draft absent from the suggestions,
  failing without the filter) and the whole interface suite; build of the interface.
- **Files**: `backend/Core/Features/AssistedDrafting.cs`, `Proposals.cs`,
  `InternalProposalsController.cs`, `FeatureEvents.cs`, `FeatureSettings.cs`,
  `OptionalFeatures.cs`, `backend/Core/Records/RecordController.cs`,
  `backend/Core/Comments/CommentsController.cs`, `backend/Core/Auth/Principals.cs`,
  `backend/Core/Audit/AuditEntry.cs`, `backend/Core/Data/AppDbContext.cs`, migration
  `AssistedDraftingRequests`, `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs`,
  `frontend/src/core/components/Proposals.jsx`, their tests
- **Documentation**: `docs/reference/assisted-drafting.md` (RED-10 ✅, API part of RED-03,
  RED-04, RED-09, RED-13, RED-14, § 5), `docs/reference/optional-features.md` (OPT-03,
  OPT-08, OPT-12 to OPT-15), `docs/reference/database.md`,
  `docs/reference/practices/readme.md` (473 ✅, 13 🔜), `docs/action-plan.md` (§ F17: the code
  starts before the launch), changelog note
- **Commit**: F17 step 1 (#534)
