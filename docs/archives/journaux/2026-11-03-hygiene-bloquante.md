# 2026-11-03 — Blocking Hygiène

<sub>[← Archives](../readme.md)</sub>

- **What**: the **Hygiène** job moves to `--strict` mode: a trailer other than
  `Signed-off-by` or a reserved term makes the pull request fail, instead of a mere
  warning. The check joins the checks required on `main`.
- **Why**: a warning is read too late; an attribution or an internal name
  published by mistake must no longer be mergeable.
- **Files**: `.github/workflows/ci.yml`
- **Documentation**: architecture § Continuous integration, CONTRIBUTING
- **Commit**: blocking hygiene
