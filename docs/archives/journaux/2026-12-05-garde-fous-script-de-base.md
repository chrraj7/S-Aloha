# 2026-12-05 — Garde-fous judges a PR with the script of its base; the tooling classed as sensitive

<sub>[← Archives](../readme.md)</sub>

- **What**: the two jobs of `garde-fous.yml` (check and risk class) now run
  `scripts/garde-fous.py` as it is on the PR's **base** (`git show "$BASE:…"`), and not
  that of its head; `SENSIBLE` includes all the verification tooling (`OUTILLAGE`), so
  that a modification of `scripts/check-*.py`, `preuve.py`, `recette.py`, `garde-fous.py`,
  `changelog.py` or of the test configuration is classed `risque-sensible`.
- **Why**: the head's script judged the PR that modified it. A branch pushed to the
  repository could turn Garde-fous green without the `outillage` label and class itself
  `risque-doc`. Local trial of 2026-12-05 on a booby-trapped diff (`main` rewritten to exit with 0 and
  display `risque-doc`): with the head's script, code 0 and `risque-doc`; with that of the
  base, “verification tooling modified without the `outillage` label”, code 1,
  `risque-sensible`; control case (one line of documentation): code 0, `risque-doc`.
- **Limit**: Preuve and Hygiène keep the `pull_request` scheme (the workflow comes from the
  PR); modifying them stays subject to `outillage` through Garde-fous.
- **Files**: `.github/workflows/garde-fous.yml`, `scripts/garde-fous.py`
- **Documentation**: `docs/reference/architecture.md` (§ Continuous integration)
- **Commit**: Garde-fous, script of the base
