# 2026-11-21 — Pull requests coming from a fork enter the circuit

<sub>[← Archives](../readme.md)</sub>

- **What**: the `contributions.yml` workflow sets on a fork PR, from the default
  branch, `contribution-externe`, its risk class and `a-verifier`. The latter is
  set again at each push, which removes `verifiee`, `contre-verifiee` and `a-corriger`. On
  merging, it thanks the author and invites them to star the repository. The PR's commits
  are read as git objects, never executed. CONTRIBUTING describes the circuit of a fork
  PR and the way to support the project without coding; the README adds the stars badge.
- **Why**: #346, the first external contribution, had received neither a risk class nor a
  circuit label, because a fork's token is read-only. Merged by squash,
  it would also have turned DCO red on `main`: the commit would have had as author
  the address of the account of the person who opened it, and not that of their `Signed-off-by`.
  It was taken up as it was in #347 and merged by rebase. Approval of the CI
  is now requested only for the first contribution (repository setting, same day).
- **Files**: `.github/workflows/contributions.yml`, `.github/workflows/garde-fous.yml`
  (comment), `CONTRIBUTING.md`, `README.md`
- **Documentation**: architecture § Continuous integration, security § Repository checks
- **Commit**: fork PRs enter the circuit
