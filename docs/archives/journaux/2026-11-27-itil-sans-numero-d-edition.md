# 2026-11-27 — ITIL cited without an edition number

<sub>[← Archives](../readme.md)</sub>

- **What**: no edition number of ITIL left in the repository: the number that followed “ITIL”
  is removed (98 occurrences, 52 files) in the README and its English part, the reference, the
  specifications of the practices, the glossary, the action plan, the ADRs, the archives, the
  changelog (published sections included), the home of the wiki, the
  “Évolution” issue template, the comments of the code and the tests. The passages where the edition carried the
  meaning (ADR-0003, ADR-0007, initial finding, journal of 2026-10-13, section 0.1.0 of the
  changelog) speak of an “old” and a “new” edition; ADR-0007 carries its
  dated revision. The file name of ADR-0007 stays unchanged, so as not to break any published
  link. Social image `partage-1280x640.png` redone: “Plateforme ITIL libre, chez vous”.
- **Why**: the maintainer's decision, in session: S-Aloha follows the published ITIL practices,
  without tying itself to an edition; a new edition is being published. Same logic
  as the page subtitles, without a number since 2026-10-13. Exception assumed to the
  principle of frozen archives and ADRs, by explicit decision.
- **Proof**: `git grep -iE "itil[ ®™-]*(v|version|\(version)? ?[0-9]"` now finds only the
  file name of ADR-0007; search for line breaks between “ITIL” and the number:
  none; social image checked by eye; wiki built as a dry run (54 pages, no number);
  `scripts/check-docs.py` and `scripts/changelog.py` without problems.
- **Files**: `.github/ISSUE_TEMPLATE/evolution.yml`, `backend/Modules/*/Models/Entities.cs`,
  `frontend/src/modules/*/config.jsx`, `tests/SAloha.Api.Tests/ItilModulesTests.cs`,
  `MigrationTests.cs`, `scripts/sync-wiki.py`, `docs/screenshots/partage-1280x640.png`
- **Documentation**: `README.md`, `CHANGELOG.md`, `docs/reference/` (product, architecture,
  glossary, business rules, database, assisted triage, `practices/`), `docs/decisions/`
  (ADR-0003, ADR-0007, ADR-0008, ADR-0015, index), `docs/archives/` (initial finding, journals
  of 2026-10-06, 07, 13, 19 and 24)
- **Left to the maintainer**: upload the social image as the social preview; touch up the
  notes of the v1.0.0 release, which still cite the edition.
- **Commit**: ITIL without an edition number
