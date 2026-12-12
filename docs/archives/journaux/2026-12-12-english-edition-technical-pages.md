# 2026-12-12 — English edition: business rules, architecture and database in English

- **What**: batch 6e of the English edition. Three reference pages are translated: business rules (roles and
  rights, consoles per role, conventions, shared rules SOC-01 to SOC-27, priority, reporting, notifications,
  traceability), architecture (overview, stack, code organisation with its commented trees, authentication, API
  summary, tests, continuous integration) and database (migrations, entities, JSON formats). The links to their
  headings follow across the documentation (54 for the business rules). The database page names the stored values
  in English (statuses, closure codes, relation types, Ishikawa families) as batch 1 left them.
- **Corrected along the way**: the business rules said that perimeters were still to implement (PER-01 to PER-12);
  they are implemented, PER-13 included. The architecture page said that the API returned EF entities with their
  navigations; it returns DTOs (ADR-0016), `IgnoreCycles` staying as a safety net.
- **Next**: the frontend page (90 KB) is a batch of its own (6f).
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6e.
