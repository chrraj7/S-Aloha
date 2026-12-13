# 2026-11-11 — Garde-fous: the risk class survives a label set on top

<sub>[← Archives](../readme.md)</sub>

- **What**: the “Classe de risque” job of the Garde-fous workflow also runs on `labeled` and
  `unlabeled`, and becomes idempotent (it reads the labels present, removes only the
  wrong classes, sets the right one again only if it is missing). A write that replaces the
  list of a PR's labels erases the class; the recomputation puts it back.
- **Why**: on 2026-11-11 at 03:21 UTC, setting `a-verifier` on #298 and #299 removed
  `risque-sensible` and `risque-code` the very second the workflow had set them; without a
  class, the verification cannot conclude to a merge. The repository being public, these
  extra runs cost nothing; setting a label already present emits
  no event, hence no loop.
- **Files**: `.github/workflows/garde-fous.yml`
- **Documentation**: no other (expected behaviour unchanged: each PR carries its class)
- **Commit**: risk class set again
