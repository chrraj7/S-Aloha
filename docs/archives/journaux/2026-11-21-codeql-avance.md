# 2026-11-21 — CodeQL in advanced configuration, to analyse fork PRs too

<sub>[← Archives](../readme.md)</sub>

- **What**: the CodeQL analysis moves from GitHub's default configuration to the
  `codeql.yml` workflow. It keeps the same languages (actions, C#, JavaScript/TypeScript), the same
  query suite and the same job names (“Analyze (…)”). It analyses each pull
  request to `main`, forks included, each push to `main` and `main` every week.
- **Why**: the default configuration never analysed #346, the first PR coming
  from a fork, neither at opening, nor after the approval of the workflows, nor after a closure
  followed by a reopening. The rule of `main` that requires a CodeQL result therefore blocked it
  endlessly, whereas the eleven required checks were green. Code scanning accepts the
  results of a run triggered by `pull_request`, forks included.
- **Setting up**: the default configuration is disabled before the merge, because it
  blocks the upload of the results of any CodeQL workflow; the analysis of this PR is then
  rerun.
- **Files**: `.github/workflows/codeql.yml`
- **Documentation**: architecture § Continuous integration, security § Repository checks
- **Commit**: CodeQL in advanced configuration
