# 2026-12-12 — Registers: the order is written, the headers sort

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. API: a practice's list accepts `sort` (`RecordController.Order`) — `reference`,
     `status` (rank in the life cycle, computed by the database), and a key of the practice
     through `SortBy`: `priority` (incidents, problems), `dueDate` (requests, improvements,
     records without a due date last); `-` prefix for descending order; without `sort`, or with
     an unknown key, the previous order (from newest to oldest);
  2. interface: the common register writes its order under the filter bar; the sortable headers
     are buttons (ascending, descending, back to the default order), the state is announced by
     `aria-sort` and the sort lives in the address, like the filters.
- **Why**: design audit of 2026-12-11, batch 6 (A25), on the maintainer's decision of
  2026-12-12 (#591). The first page of a register did not say what it showed, and its headers
  were inert.
- **Not changed**: closed records are not hidden by default (same decision); on a phone, where
  the rows are cards without headers, the order is written but cannot be changed.
