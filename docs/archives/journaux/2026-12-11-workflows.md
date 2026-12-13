# 2026-12-11 — Workflows reviewed: wiki removed, release tags, Dependabot, CI duration

<sub>[← Archives](../readme.md)</sub>

- **What**: four points from a review of the workflows.
  1. **Wiki removed**: the maintainer disabled the wiki; `wiki.yml` and `scripts/sync-wiki.py`
     are deleted, the documentation protocol (§ 6) and the "Support" page (Bronze reward)
     follow.
  2. **Release tags restricted**: `publication.yml` only starts on a numeric `vX.Y.Z` tag (no
     suffix, no pre-release, no leading zero) pushed by the maintainer, and only sets `latest`
     on the highest version; `agent.yml` only attaches its archives to a release by the
     maintainer on a version tag. A repository rule reserves the creation of `v*` tags to
     administrators.
  3. **Explicit Dependabot merge**: the conditions are written at the top of `dependabot.yml`; the
     type of each dependency is read from the metadata of Dependabot's commits (`update-type`),
     no longer from an expression on the description; a refusal, or a missing or unknown type,
     leaves the PR for manual handling; a table of the decision goes into the run summary.
  4. **Shorter CI, after measurement** (20 successful CI runs, 8 of CodeQL): median wall-clock
     duration of 5 min; critical path: the API "Tests" step (196 s, including 38 s of restore and
     build) and CodeQL's "Analyze (csharp)" (4.3 min, including 156 s of build). CodeQL builds
     the three test projects at once, through a solution written in the job (95 s → 80 s
     locally), without the Roslyn analysers, which it does not use and which the API job runs
     (74 s → 64 s locally). Tried then removed: downloading the tests' PostgreSQL image in the
     background; the wait before the tests (≈ 50 s) does not come from it, and decompression
     slows the build down (61 s instead of 38 s). No check removed or weakened.
- **Why**: the wiki no longer exists; an account other than the maintainer's could publish
  images, and a patch release of an old series would have moved `latest` backwards; an expression
  on the description read the version without the type that Dependabot itself provides; CI waits
  are long.
- **Verified**: the new Dependabot reading replayed on #511 to #514 (merge accepted), and on a
  simulated major version and a simulated commit by another author (refused); actionlint and
  zizmor; the durations can be read on the PR's CI.
- **Documentation**: `docs/documentation-protocol.md` (§ 6), `docs/readme.md`,
  `docs/reference/architecture.md`, `docs/reference/operations.md`,
  `docs/reference/security.md`, `docs/sponsoring.md`
- **Commit**: Workflows reviewed
