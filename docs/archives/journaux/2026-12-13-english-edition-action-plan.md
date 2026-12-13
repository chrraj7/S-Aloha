# 2026-12-13 — English edition: action plan and documentation protocol in English

- **What**: batch 6i, the last of batch 6 of the English edition. The action plan (649 lines: next session,
  blockers, defects, gaps, decisions to make, production, quality, functional roadmap with workstreams F13 to
  F19 and leaving the MVP, community) and the documentation update protocol are translated. The links to their
  headings follow across the documentation, archives included.
- **Kept as the code reads it**: the changelog's unreleased section is still headed “Non publié” (the heading
  `scripts/changelog.py` reads, tooling of batch 7); the compose profile `fonctionnalites` keeps its name; test
  names keep their identifiers.
- **Adapted to this edition**: F17 notes that the drafts are in English here (French on `main`).
- **Batch 6 complete**: every page of the documentation outside `docs/archives/` is in English. What remains in
  French belongs to other batches: `CHANGELOG.md` and the pending `changelog.d/` notes (format read by tooling),
  the dated archives (kept as written).
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6i.
