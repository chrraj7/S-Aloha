# 2026-12-12 — English edition: stored values in English

- **What**: batch 1 of the English edition. The values the code stores, compares and exchanges move from French
  to English (British spelling): statuses of every practice, closure and resolution codes, impact, urgency, risk,
  criticality and severity levels, CI types, environments and lifecycles, relationship types, audit actions and
  origins, feature and SLA states, project methods, phases and item types, regulatory statuses, logo themes, the
  basis of a probable outage. The change type "Urgent" becomes "Emergency" (the ITIL term); the console's
  "Urgent" tile is a different notion and keeps its name. The CMDB CSV import expects English headers
  (`name;type;environment;location;owner;status`). The organisation's logos are exchanged as `light` and `dark`.
  The `EnglishValues` migration converts an existing database by exact match over the listed columns, rebuilds
  two filtered unique indexes on the English statuses, and translates the default perimeter's seed.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English); the values come
  first because the interface, the API messages and the assisted features compare them.
- **Files**: the value sets and comparisons in `backend/`, `features/` and `frontend/src/`, the API, feature and
  interface tests, the demo data (`demo/donnees/`), `backend/Core/Data/Migrations/` (`EnglishValues`), the
  language model instructions that name these values.
- **Documentation**: `docs/reference/base-de-donnees.md` (the migration, logo themes); a note in `changelog.d/`.
  The other pages still quote the French values until the documentation batch. Sentences of the interface and
  API messages that embed a value now mix both languages until their batches.
- **Commit**: English edition, batch 1.
