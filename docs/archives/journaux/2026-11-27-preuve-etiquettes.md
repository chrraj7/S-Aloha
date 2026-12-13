# 2026-11-27 — Preuve reads the labels at the time of the job

<sub>[← Archives](../readme.md)</sub>

- **What**: the CI's **Preuve** job reads the PR's labels through the API at the time it
  runs (`gh api …/issues/<n>/labels`, read token: `issues` and `pull-requests`), and no
  longer from the `pull_request` event. It shows them in its log.
- **Why**: the instruction “set `preuve-non-requise`, then rerun this job” did not work:
  a rerun replays the original event, without the label set since. Observed on
  #436: rerun after setting it, Preuve read an empty list and failed; the PR had to be closed then
  reopened to rerun the whole CI. Garde-fous is not concerned: it reruns on its own
  on `labeled`.
- **Proof**: actionlint 1.7.12 and zizmor 1.31.1 (the CI's versions) without remarks; the
  read command returns `outillage,preuve-non-requise,risque-sensible` for #436, and
  `scripts/preuve.py` accepts it; the required check keeps its name, `Preuve`.
- **Files**: `.github/workflows/ci.yml`
- **Documentation**: `CONTRIBUTING.md` (§ Preuve and Garde-fous), `docs/reference/architecture.md`
  (§ Continuous integration)
- **Commit**: Preuve reads the current labels
