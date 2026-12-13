# 2026-12-13 — English edition: decision records in English

- **What**: batch 6h of the English edition. The 31 architecture decision records and their index
  (`docs/decisions/`, about 143 KB) are translated: header (date, status, decision-maker), context,
  decision, consequences, alternatives considered, addenda and the maintainer's decisions. The records are
  translated as they stand, without updating them: a decision is never rewritten afterwards, and what was
  true at its date stays as written (ASP.NET Core 8 in ADR-0004, `EnsureCreated` in ADR-0008…). The
  template of the index uses the English headings (Context, Decision, Consequences, Alternatives
  considered).
- **Adapted to this edition**: ADR-0030 says that the drafts are written in English (in French on
  `main`); ADR-0027 gives the English labels and address of this edition (“IT service management”,
  “Settings”, `?new=1`, the “Inventory agents” tab).
- **Checks**: `scripts/check-docs.py` without errors; no edition number of ITIL (ADR-0007 keeps “an older
  edition” and “a new edition”).
- **Commit**: English edition, batch 6h.
