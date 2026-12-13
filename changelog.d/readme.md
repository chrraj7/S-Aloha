# Pending changelog notes

One note per file, `<identifier>.md` (the issue or the rule handled, in lower case,
digits and hyphens), written in the PR of the change. The first line gives the section
of the unreleased part (`### Ajouté`, `### Modifié`, `### Corrigé`, `### Sécurité`, `### Retiré`
or `### Mise à jour`: the headings `scripts/changelog.py` still reads), the rest is the bulleted
list of the note:

```markdown
### Corrigé

- **CSV exports**: a cell with a carriage return is put in quotes (REP-08).
```

A note can carry several sections, each followed by its bullets; each piece is
poured under its own (since 2026-12-05, #485):

```markdown
### Modifié

- **Console**: five rows per list, with their total.

### Corrigé

- **Console**: an incident at risk is no longer counted twice.
```

An unknown section or one without bullets, or a first line that is not one, is refused
by the CI's "Documentation" check.

`python3 scripts/changelog.py` checks the notes; `--assembler` pours them into
[`CHANGELOG.md`](../CHANGELOG.md) and deletes their files, at Monday's publication
pass ([protocol](../docs/documentation-protocol.md#3-log-the-subjects-handled)).
