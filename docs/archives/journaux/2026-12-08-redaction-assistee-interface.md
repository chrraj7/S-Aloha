# 2026-12-08 — Assisted drafting, interface side (F17, step 3)

<sub>[← Archives](../readme.md)</sub>

- **What**: `frontend/src/core/components/AssistedDraft.jsx`.
  - `IncidentKnowledge`: on the incident record, with assisted drafting enabled, a “Knowledge” panel for a Resolved or Closed incident whose resolution is filled in. It lists the linked articles, or shows the invitation computed without a model (RED-02).
  - `ProblemReview`: on the problem record, for a manager of the perimeter, as soon as one of the linked incidents (10 read at most) is major.
  - `AssistedDraft`, common to both: the task is offered only if the Admin offers it. The user's last request on the record is read again every 3 seconds as long as it is open; a failure shows its reason and “Try again”.
  - The ready draft opens in side-by-side review (`.draft-panes`, two panes the height of the screen, one below the other on a narrow screen). Above: the warnings (reasons of the draft) and the changed record.
  - An article is edited (type, title, summary, content with Markdown preview, keywords), then “Create the article draft” leads to the created article. The review fills in the description through the modification of the problem (`X-S-Aloha-Proposal`, description combined like the API). “Redo” dismisses then requests again; “Dismiss” dismisses.
  - `AssistedDraftingSettings`: the Admin's settings.
  - Assistance space: an “Assisted drafting” section.
- **Why**: third step of workstream F17 ([ADR-0030](../../decisions/adr-0030-assisted-drafting.md)).
- **Limit**: the usual duration of a request is not shown; it will come from the measurement (step 4).
- **Trials**: `AssistedDraft.test.jsx` (8 tests):
  - invitation without a request before the click, then “Being prepared…”;
  - no invitation for an open incident or one already linked to an article;
  - failure with a reason and a new attempt; task withdrawn by the Admin;
  - review with warnings and changed record, modified article created then opened;
  - “Redo”;
  - review added under its subheading; no review without a major incident;
  - settings saved.
  - The whole interface suite (441 tests) and its build.
- **Files**: `frontend/src/core/components/AssistedDraft.jsx`, `frontend/src/core/pages/admin/AssistedDraftingSettings.jsx`, `OptionalFeatures.jsx`, `frontend/src/modules/incident-management/pages/IncidentDetail.jsx`, `frontend/src/modules/problem-management/pages/ProblemDetail.jsx`, `frontend/src/modules/registry.js`, `frontend/src/api.js`, `frontend/src/styles.css`, their tests
- **Documentation**:
  - `docs/reference/assisted-drafting.md`: RED-02, RED-08, RED-09, RED-13 ✅, § 4;
  - `docs/reference/optional-features.md`;
  - `docs/reference/frontend.md`;
  - `docs/reference/practices/readme.md` (484 ✅, 2 🔜);
  - `docs/action-plan.md`, `README.md`, `docs/readme.md`;
  - changelog note.
- **Commit**: F17 step 3
