# 2026-12-07 — External contributions: their trailers accepted, their texts left as they are

<sub>[← Archives](../readme.md)</sub>

- **What**: the **Hygiène** job no longer refuses, in a pull request coming from a fork, a
  trailer other than `Signed-off-by` (a co-author line, for example): it notes it
  (`::notice::`). Reserved terms stay checked everywhere, and the rule of the single trailer
  stays whole for the project's commits. The script recognises the fork in the GitHub event
  (`GITHUB_EVENT_PATH`); outside CI, it stays strict. Removing the footer
  (`commentaires.yml`) now touches only the texts of the repository's owner: the description
  of another author's PR, edited by the maintainer, stays as it is.
- **Why**: the maintainer's decision of 2026-12-07: the rule that removes these mentions applies
  to the project's texts and commits, not to those of contributors, who keep theirs.
  Context: first contribution coming from a fork (#508). The same day, the
  `contributions.yml` workflow, failing at startup since 2026-12-05 (GitHub now blocks by
  default `pull_request_target` on a public repository), is allowed by an Actions policy of the
  repository.
- **Trials**: disposable repository, a commit with a co-author line and `Signed-off-by`: fork
  event, code 0, trailer noted; deleted fork (`head.repo` empty), code 0; internal PR and
  local run without an event, code 1, trailer refused; fork with a reserved term in an
  added line, code 1. Footer removal: a contributor's PR carrying the pattern, left
  as it is; the owner's PR without the pattern, nothing to do; with the pattern, API call.
- **Files**: `scripts/check-hygiene.py`, `scripts/retirer-pied.py`
- **Documentation**: `CONTRIBUTING.md` (§ Preuve and Garde-fous, English summary),
  `docs/reference/architecture.md` (§ Continuous integration)
- **Commit**: Hygiène, external contributions
