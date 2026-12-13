# 2026-12-13 — English edition: the tooling comments in English (batch 7f)

<sub>[← Archives](../readme.md)</sub>

- **What**: the comments of the verification tooling, which Garde-fous protects (`outillage`): the workflows
  `agent`, `commentaires`, `contributions`, `dependabot`, `dependabot-suivi`, `filet`, `fusion-office`, `garde-fous` and
  `publication`, `dependabot.yml`, the scripts `check-audit-npm.py`, `check-docs.py`, `check-hygiene.py`,
  `garde-fous.py`, `preuve.py`, `recette.py` and `changelog.py` (comments and docstrings), `ApiFixture.cs` and
  `SAloha.Api.Tests.csproj`. About 70 comment blocks and a dozen docstrings.
- **Left as they are**: `ci.yml`, `codeql.yml` and `pages.yml`, which the publication pull request already changes
  (#692); job names and required check names (Garde-fous, Preuve, Recette…), labels (`outillage`, `risque-code`…),
  command-line options (`--etiquettes`, `--fonctionnalites`) and the messages the scripts print, which a later
  pull request can translate with their tests.
- **Corrected on the way**: `recette.py` cited `docs/reference/exploitation.md`, renamed `operations.md` in batch 6.
- **Verified**: the scripts compile; the workflows parse as YAML; `check-docs.py` finds no problem.
