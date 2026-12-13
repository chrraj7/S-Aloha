# 2026-12-12 — Lists: common pagination, two searches told apart, filter bar on a phone

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `core/components/Pager.jsx`: the pagination of registers becomes a component, reused by the
     staging area and by the audit log (which wrote "Précédente · Page 1 sur 2 · Suivante"); the
     numbers are written in the French format;
  2. Knowledge: "Search first" has a field labelled "Describe the symptom" and a "Search"
     button; the register field, below, is called "Filter the articles", with a "Filter" button
     (`searchLabel`, `searchSubmit` of a register's configuration);
  3. at 640 px and below, a register's filter bar is a grid: the search and its button on one
     line, each filter across the full width, under its label.
- **Why**: design audit of 2026-12-11, batch 6 (A21 for the pagination, A32, A33). Two "Search"
  buttons followed each other on the knowledge page without saying what set them apart; at
  390 px the "Status" label floated far from its list.
- **Rest of batch 6**: the filter bars with only placeholder texts (users, audit log, inventory,
  service mapping, history) to label; the order of a register to write and sorting by header
  (A25), which requires an API parameter.
