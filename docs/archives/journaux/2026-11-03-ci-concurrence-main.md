# 2026-11-03 — CI of main: each commit keeps its run

<sub>[← Archives](../readme.md)</sub>

- **What**: the concurrency group of `ci.yml` is per commit on `main` (without
  cancellation) and per branch on a pull request (with cancellation). The *Images edge* job has
  its own group, one publication at a time, and publishes only if its commit is still
  the head of `main`.
- **Why**: on 2026-11-03, three automatic merges within a few minutes (#213, #232,
  #235) cancelled the runs of the first two: only the last one got Recette and DCO,
  and the safety net (`filet.yml`) does not see a commit whose run is cancelled.
- **Files**: `.github/workflows/ci.yml`
- **Documentation**: architecture § Continuous integration
- **Commit**: CI concurrency on main
