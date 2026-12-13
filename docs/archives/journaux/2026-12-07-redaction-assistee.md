# 2026-12-07 — Specifies assisted drafting (F17): RED-01 to RED-14, ADR-0030 proposed

<sub>[← Archives](../readme.md)</sub>

- **What**: specification of a fourth assisted feature, **assisted drafting**
  ([reference document](../../reference/assisted-drafting.md), 14 RED rules in batch 3,
  [ADR-0030](../../decisions/adr-0030-assisted-drafting.md) proposed, workstream
  [F17](../../action-plan.md#assisted-drafting-f17)). At a user's request, a language
  model prepares the draft of a knowledge article drawn from a resolved incident, or of the
  review of a major incident in the description of the linked problem. The draft is a
  proposal: only its requester sees it, reviews it side by side with its sources, edits it,
  accepts or discards it, and stays the author; references, dates, times and numbers are checked
  in the sources; measurement and calibration like the Assisted CMDB.
- **Why**: the article and the review are the text that a service desk does not write, and that
  is then missing for search and assisted triage. A chat assistant built into the console was
  studied and set aside the same day: text impossible to validate, conversations to keep,
  no measurement; free discussion goes through the MCP server.
- **The maintainer's review** (the same evening, “ok for the recommendations”): draft visible and
  decided only by its requester (their perimeters bounded the sources); never recomputed, even
  when the record changes, automatic closure of an incident included; dates and times written
  `JJ/MM/AAAA HH:mm`, organisation time, so that the check can be computed; work notes
  kept and flagged; limit of requests per hour as an Admin setting; review in a
  frame the height of the screen; amendments to OPT-14, OPT-15 and OPT-28. A request comes before
  a background analysis; the review is added under a subheading when the description is filled in;
  the rule on numbers is measured at calibration; drafts in French. An entry “Resolved incidents
  without an article” in the Assistance space, suggested, is not retained.
- **Documentation**: `docs/reference/assisted-drafting.md`, `docs/decisions/adr-0030-assisted-drafting.md`
  and the index of decisions, `optional-features.md` (§ 1, OPT-03, OPT-08, OPT-14,
  OPT-15, OPT-28), `practices/knowledge-management.md` (KB-12, KB-16),
  `practices/incident-management.md` (INC-19), `practices/problem-management.md` (PRB-22),
  `reporting.md` (REP-70), `security.md`, `frontend.md`, `glossary.md`, `practices/readme.md`
  (summary: 472 ✅, 14 🔜), `docs/readme.md` (the organisation is no longer “to come”),
  `docs/action-plan.md` (§ F17; the row after 1b settled: issue S-Aloha Mobile#8 opened)
- **Next**: the code, in five steps, after the launch (after 2027-01-26).
- **Commit**: specification of assisted drafting (RED-01 to RED-14, ADR-0030)
