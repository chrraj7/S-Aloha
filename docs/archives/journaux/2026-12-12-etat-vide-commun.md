# 2026-12-12 — Common empty state

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `core/components/EmptyState.jsx`: title, explanation, action; `plain` without a card frame;
  2. common register: an empty list is no longer a grey row in the table. Empty register: its
     title (`empty`, a string or `{ title, text }`) and the creation button if the role allows
     it, the bar then showing neither a second button nor a sort order; filter with no result:
     "Nothing matches these filters" and "Clear the filters";
  3. the three hand-written empty state cards (staging area, discovery, duplicates) go through
     the component;
  4. empty request catalogue: "Manage the catalogue" for the manager (filled button, the one in
     the header hidden), "Make a free request" for everyone; search with no result: an empty
     state with the free request;
  5. standard change models and corrective actions of a problem: an empty state that explains
     and carries the only creation button;
  6. regulatory notifications: the empty state says that a notification is created from the
     incident.
- **Why**: design audit of 2026-12-11, batch 5 (A16), remainder: the empty state had three forms
  (card, table row, bare sentence) and two of them led nowhere.
- **Not changed**: the secondary tables of records and settings keep their "No…" row; the API.
