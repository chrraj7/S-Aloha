# 2026-11-04 — The `fusion-office` label is no longer lost

<sub>[← Archives](../readme.md)</sub>

- **What**: the `fusion-office.yml` workflow sets the `fusion-office` label again on a merged
  PR that does not carry it, as soon as the maintainer's account comments “Fusion
  d'office” on it. It only reads the API and runs nothing from the repository.
- **Why**: #254 was merged on 2026-11-04 with that comment but without
  the label, whereas #252 and #253, merged in the same pass, carry it. The tracking of
  automatic merges relies on this label.
- **Files**: `.github/workflows/fusion-office.yml`
- **Documentation**: architecture § Continuous integration
- **Commit**: `fusion-office` label set again automatically
