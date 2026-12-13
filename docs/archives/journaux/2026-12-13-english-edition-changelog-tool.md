# 2026-12-13 — English edition: the changelog tool reads English headings (batch 8b)

- **What**: `scripts/changelog.py` expects the sections Added, Changed, Fixed, Security, Removed and Upgrading
  (Keep a Changelog names; Upgrading takes the place of “Mise à jour”) and pours the notes into “## Unreleased”; its
  docstring and messages are in English. The 96 pending notes, the unreleased heading of `CHANGELOG.md`, the readme of
  `changelog.d/` and the documentation protocol follow.
- **Why**: last French part of the changelog after batch 8a; a note written with a French heading is now refused, as an
  unknown heading always was.
- **Checks**: `--assembler` tried on a copy (96 notes poured under the six headings, in order); a note headed
  `### Corrigé` is refused. Touches `scripts/changelog.py`: needs the `outillage` label.
