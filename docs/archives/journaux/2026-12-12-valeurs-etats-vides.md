# 2026-12-12 — Correct values and empty states

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `numberFr` in `core/fields.js`; the `number` fields of a record and the durations of the
     measurements go through it;
  2. an unchecked checkbox is displayed as "<question>: no";
  3. the common register tells the empty register apart from the filter with no result
     ("Nothing matches these filters", "Clear the filters" button);
  4. `Loading` on Health, Users, Duplicates and Optional features;
  5. statuses as badges: links of a record, notifications of an incident, standard change
     models, perimeters, resilience criticalities (same tone as the inventory);
  6. resilience: what a rebuild record is missing in short words ("Duration",
     "Procedure", "Test"), the detail on hover and for screen readers;
  7. project: "Abandonment reason" only for an abandoned project, and at the "Abandon" step;
  8. search: "same words", "same topic", "same words, same topic" instead of "words and
     meaning".
- **Why**: design audit of 2026-12-11, batch 5 (A15, A16, A17, A18, A35, A42, A47). A project
  record wrote "Budget 250000" under a "250 000" header; "Severity: No" did not state the
  question; a search with no result answered "No incident recorded" in a register of 41
  incidents.
- **Verified** on the laboratory: budget "90 000", durations "29,0 s" and "8,7 s", "Security
  (cyber) incident: no", search with no result then "Clear the filters" (25 rows come back),
  resilience and perimeters as badges; no page error.
- **Not done**: a common empty state component for every list (title, explanation, action);
  only the common register is handled here.
