# 2026-11-03 — One file per subject for the journal and the changelog

<sub>[← Archives](../readme.md)</sub>

- **What**: each PR writes its journal entry in
  `docs/archives/journaux/YYYY-MM-DD-identifier.md` and its changelog note
  in `changelog.d/<identifier>.md`; no more index of journals to complete.
  `scripts/changelog.py` checks the notes in CI and pours them into “Unreleased” on Mondays;
  `scripts/check-docs.py` checks the names of the entries.
- **Why**: the 16 PRs opened on 2026-11-03 all modified
  `docs/archives/readme.md`, 12 of them `CHANGELOG.md` and each batch the same journal
  of the day; each merge put the following ones in conflict (#211, #212 and #213 were).
- **Files**: `scripts/changelog.py`, `scripts/check-docs.py`, `.github/workflows/ci.yml`,
  `changelog.d/`
- **Documentation**: documentation protocol (§ 2 and § 3), `docs/readme.md` (what goes where),
  index of the archives, header of `CHANGELOG.md`
- **Commit**: journal and changelog per subject
