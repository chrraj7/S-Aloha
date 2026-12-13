# 2026-11-03 — Garde-fous: the risk class is no longer cancelled by a label

<sub>[← Archives](../readme.md)</sub>

- **What**: the concurrency of the Garde-fous workflow moves from the workflow to each job. A
  label set just after a PR was opened cancelled the whole run born from the
  opening, the “Classe de risque” job included; since that job does not run on `labeled`, the
  PR stayed without a `risque-*` label.
- **Why**: observed on #243; a PR without a risk class escapes the classification
  on which the merge rules depend.
- **Files**: `.github/workflows/garde-fous.yml`
- **Documentation**: no other (expected behaviour unchanged)
- **Commit**: risk class not cancelled
