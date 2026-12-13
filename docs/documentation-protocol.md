# 🔄 Documentation update protocol

<sub>[← Documentation](readme.md)</sub>

> The routine that keeps the documentation aligned with the code and archives the subjects handled.
> It runs at regular intervals during the work, and at the latest before each
> commit ([ADR-0002](decisions/adr-0002-documentation-in-the-repository.md)).

## In short

```mermaid
flowchart LR
    A["1. Detect<br/>what has changed"] --> B{"Change?"}
    B -- no --> Z["Nothing to do"]
    B -- yes --> C["2. Update<br/>the reference"]
    C --> D["3. Log<br/>the subjects handled"]
    D --> E["4. Settle<br/>the action plan"]
    E --> F["5. Check"]
```

## 1. Detect

Point of comparison: the routine's last run (commit and state of the working
tree). Sources:

- `git log` since the last run, `git status`, `git diff HEAD`;
- the decisions made in session (validated by the decision-maker);
- the defects opened or closed in [GitHub Issues](https://github.com/chrraj7/S-Aloha/issues).

If nothing has changed, the routine stops there.

## 2. Update the reference

Each change is folded into the [`reference/`](reference/) document concerned,
**in place**. Mapping:

| What has changed | Document to update |
|---|---|
| `backend/Modules/*/Controllers`, routes, policies | [architecture](reference/architecture.md) § API, the practice's document in [`practices/`](reference/practices/readme.md) (§ 2 and § 9) |
| Business rule of a practice (statuses, transitions, deadlines) | the practice's document in [`practices/`](reference/practices/readme.md): mark 🔜 → ✅ when the rule is implemented |
| Shared rule (roles, console, references, priority) | [business rules](reference/business-rules.md) |
| `Models/Entities.cs`, `AppDbContext` | [database](reference/database.md) |
| `backend/Core/Auth`, `Program.cs` (auth, CORS, JWT) | [architecture](reference/architecture.md), [security](reference/security.md) |
| `appsettings.json`, `docker-compose.yml`, Dockerfiles | [operations](reference/operations.md) |
| `frontend/src/modules/registry.js` | [product](reference/product.md) (map), [frontend](reference/frontend.md) |
| `App.jsx`, `core/`, `modules/*/pages` | [frontend](reference/frontend.md) § Routes and Structure |
| `styles.css`, theme, visual components | [frontend](reference/frontend.md) § Design; screenshots |
| New business or technical term | [glossary](reference/glossary.md) |
| Feature visible to the user | [README](../README.md), and a note in [`changelog.d/`](../changelog.d/readme.md) for the [changelog](../CHANGELOG.md) |
| Structuring decision made | new ADR in [`decisions/`](decisions/readme.md) |

A changed interface makes the **screenshots** obsolete: regenerate them
(`docs/screenshots/`, same file names) from an instance loaded with the data
of the demo mode, without a test record, numbering gap or internal address
visible.

The **sharing image** (`docs/screenshots/partage-1280x640.png`, 1280 × 640) takes up the
brand, the three assisted features and the screenshot of assisted triage's probable outage
(`27-tri-assiste-panne-probable.png`, since 2026-11-24): it is redone with them. It is also the repository's
**social preview**, shown when a link to GitHub is shared. GitHub offers no API
to change it: the maintainer uploads it again in *Settings → General → Social
preview → Edit → Upload an image*.

## 3. Log the subjects handled

Each subject handled has **its own file**: `archives/journaux/YYYY-MM-DD-identifier.md`,
where the identifier is the issue or the rule handled (`2026-11-03-125.md`, `2026-11-03-per-07.md`),
in lowercase letters, digits and hyphens. Two PRs opened on the same day thus never write
in the same file, and there is no index to maintain: the folder, sorted by name, reads in
chronological order. An entry is **frozen** as soon as it is merged, like any archive. The
one-file-per-day journals (`archives/journal-YYYY-MM-DD.md`, until 2026-11-02)
stay as they are.

Format of an entry:

```markdown
# YYYY-MM-DD — Title of the subject

- **What**: what was done, in one or two sentences
- **Why**: the original need, defect or decision
- **Files**: the main files touched
- **Documentation**: the documents updated, ADR created where relevant
- **Commit**: the issue or identifier handled (the hash only exists after the merge)
```

A journal is not a changelog of files: it tells **subjects** (a
feature, a fix, a decision), to find out later what was done,
when and why.

The **changelog** note follows the same rule: one note per file in
[`changelog.d/`](../changelog.d/readme.md), never in `CHANGELOG.md` directly.
`python3 scripts/changelog.py` checks the notes (the CI's "Documentation" check);
`--assembler` pours them into the unreleased section (still headed "Non publié", the heading the tool reads), at Monday's publication pass.
A PR opened before this change converts its entry and its note at the next update
of its branch.

## 4. Settle the action plan

A finished workstream **leaves** [`action-plan.md`](action-plan.md) and joins the day's journal
entry ("Settled from the action plan: …"). The plan keeps only what remains to
be done. A new workstream, discovered along the way, enters it.

## 5. Check

```bash
python3 scripts/check-docs.py     # links, anchors and cited paths
```

Then check that no document cites a private third-party project, a real secret or an assistance
tool, as the repository is public.

The routine **does not commit**: the commit remains a decision of the maintainer, who adds
the updated documentation to it.

## 6. Wiki: withdrawn

The GitHub wiki, a generated mirror of `docs/`, has been **switched off since 2026-12-11**: the
documentation is read in the repository, which is authoritative
([ADR-0002](decisions/adr-0002-documentation-in-the-repository.md)). The workflow that published it
and its generator were removed the same day.
