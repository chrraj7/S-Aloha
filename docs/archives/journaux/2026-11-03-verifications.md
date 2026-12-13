# 2026-11-03 — Automatic checks: proof, safeguards, risk, safety net

<sub>[← Archives](../readme.md)</sub>

- **What**: new pull request checks — **Preuve** (the PR's tests fail
  on the base code), **Garde-fous** (no test removed, reduced or disabled;
  verification tooling modified only with the `outillage` label), **Dépendances
  ajoutées** (high vulnerabilities, incompatible licences), **Workflows** (actionlint,
  zizmor); risk class set as a label; `main-rouge` issue when the CI of `main`
  fails. Four zizmor findings fixed: two expression injections
  (`github.actor` in `docker login`, `ci.yml` and `publication.yml`), a forgeable bot
  condition (`dependabot.yml`, replaced by reading the commits' authors),
  `issue_comment` trigger justified (`commentaires.yml`).
- **Why**: the verification of a PR relied on declared verdicts; the proof of the
  fix, the integrity of the tests and the risk class become computed facts,
  replayed at each push.
- **Files**: `scripts/preuve.py`, `scripts/garde-fous.py`, `.github/workflows/ci.yml`,
  `.github/workflows/garde-fous.yml`, `.github/workflows/filet.yml`,
  `.github/workflows/dependabot.yml`, `.github/workflows/publication.yml`,
  `.github/workflows/commentaires.yml`
- **Documentation**: architecture § Continuous integration, security § Repository checks,
  CONTRIBUTING (Preuve and Garde-fous)
- **Commit**: automatic checks
