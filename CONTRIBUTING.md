# Contributing to S-Aloha

Thank you for your interest. S-Aloha is distributed under [AGPLv3](LICENSE): every
contribution is published under the same licence. Everyone agrees to follow the
[code of conduct](CODE_OF_CONDUCT.md).

## Two editions, one flow

S-Aloha has two editions in this repository:

- **`main`**, the reference edition, in French;
- **`pub/en`**, the English edition, translated from `main` and kept in step with it.

Changes flow one way, from `main` to `pub/en`:

- a **feature or a fix** goes to `main` (issues and pull requests are welcome there in
  English); it is then carried over to the English edition;
- a **translation fix** or an improvement to the English wording goes to `pub/en`, in a
  pull request based on that branch (`--base pub/en`).

## Where to start

- The [S-Aloha roadmap](https://github.com/users/chrraj7/projects/3) board shows what is left
  to do, taken from the [action plan](docs/action-plan.md).
- The [`good first issue`](https://github.com/chrraj7/S-Aloha/issues?q=is%3Aissue+is%3Aopen+label%3A%22good+first+issue%22)
  issues are written for a first pass: context, files involved, definition of done.
  The [`help wanted`](https://github.com/chrraj7/S-Aloha/issues?q=is%3Aissue+is%3Aopen+label%3A%22help+wanted%22)
  ones need a little more context.
- Say in the issue that you are taking it, to avoid duplicate work.
- Run the application **without Active Directory** in demo mode:

  ```bash
  S_ALOHA_VERSION=en docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d --build
  ```

  then sign in at http://localhost with `demo.admin` / `Demo-Admin-2026`
  (other accounts: [README](README.md#try-it-in-5-minutes)).
- To know **what** to implement: each ITIL practice has its specification in
  [`docs/reference/practices/`](docs/reference/practices/readme.md), whose summary table
  counts the 🔜 "to implement" rules by practice and by batch. Each rule has an identifier
  (`INC-15`) to cite in your pull request and acceptance scenarios that serve as tests; the
  [how-to](docs/reference/practices/readme.md#mode-demploi-pour-implémenter-une-règle)
  says what to update in the same pull request.
- To understand the code: [architecture](docs/reference/architecture.md), and to add a
  screen or a module: [frontend](docs/reference/frontend.md).
- The mobile app (iOS, Android, Expo) has its own repository,
  [S-Aloha-mobile](https://github.com/chrraj7/S-Aloha-mobile), kept in English, with the
  same rules: signed-off commits (DCO), pull request with green checks. A change to the API
  that the mobile app needs is proposed here.

## Reporting a bug or proposing an improvement

[Issues](https://github.com/chrraj7/S-Aloha/issues) are the project's source of truth
([ADR-0001](docs/decisions/adr-0001-github-issues-source-of-truth.md)). Use the templates
provided, and say whether you are using the English edition. A security vulnerability
**never** goes through a public issue: see [SECURITY.md](SECURITY.md).

## Proposing a change

1. One pull request per topic, from `main` (or from `pub/en` for a translation fix).
2. Run the checks before pushing:

   ```bash
   TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/SAloha.Api.Tests   # API, Docker required
   dotnet test tests/SAloha.Features.Tests                                # optional features container
   dotnet test tests/SAloha.Agent.Tests                                   # inventory agent, no network or database
   dotnet format whitespace --folder                                      # whitespace of the C# code (.editorconfig, checked by CI)
   cd frontend && npm test && npm run build                               # interface
   python3 scripts/check-docs.py                                          # documentation
   ```

3. The documentation is updated in the same pull request as the code
   ([ADR-0002](docs/decisions/adr-0002-documentation-in-the-repository.md)), following the
   [documentation protocol](docs/documentation-protocol.md).
4. CI must be green for the pull request to be merged.

Commit messages in the indicative mood, describing the change; in English on `pub/en`.

## After the pull request is opened

A pull request opened from your fork follows the same path as the project's own:

1. **First contribution**: GitHub waits for the maintainer to approve running CI. Your
   following pull requests start it without waiting.
2. The checks run on every push: CI, DCO, Hygiène (hygiene), Garde-fous (safeguards), CodeQL. The risk class is
   set from the files touched (`risque-doc`, `risque-code`, `risque-sensible`).
3. The pull request is then reviewed against its issue and the specification. If changes
   are requested, they come in a review; push the fixes to the same branch, and every push
   runs the checks again.
4. **Merge by rebase**: your commits land as they are, with your name and your sign-off.
   Keep few of them: one per topic, ideally a single one, each signed off with its author's
   address (see below).

## Developer Certificate of Origin (DCO)

Every commit carries the line `Signed-off-by: First Last <address>`, added by
`git commit -s`. With this sign-off, you certify that you have the right to submit your
contribution under the project's licence, according to the
[Developer Certificate of Origin 1.1](https://developercertificate.org/). You keep your
rights; no assignment is asked
([ADR-0010](docs/decisions/adr-0010-developer-certificate-of-origin.md)).

Forgot it on the last commit: `git commit --amend -s --no-edit`, then
`git push --force-with-lease` to your branch.

The **DCO** job of the CI checks it on every pull request: a commit without a
`Signed-off-by` at its author's address blocks the merge. To sign off every commit of the
branch afterwards: `git rebase --signoff main` (or `pub/en`).

## Proof and safeguards

A pull request that changes the code of the API, of the optional features container
(`features/`) or of the interface adds or changes a test that **fails without its change**:
the **Preuve** (proof) job replays its tests on the code of the base branch and checks it
([`scripts/preuve.py`](scripts/preuve.py)). The **Garde-fous** (safeguards) job refuses a pull request
that deletes, reduces or disables tests, or changes the verification tooling (workflows,
check scripts, test configuration) without the maintainer's approval
([`scripts/garde-fous.py`](scripts/garde-fous.py)). A refactoring with no observable effect
says so in its description: the maintainer then sets `preuve-non-requise` and runs the
**Preuve** job again, which reads the pull request's labels when it runs.

The **Hygiène** (hygiene) job, a required check, refuses the project's reserved terms (internal
names and addresses that the public repository must not contain) and, in the project's own
commits, any trailer other than `Signed-off-by` (co-author line, a tool's session link):
[`scripts/check-hygiene.py`](scripts/check-hygiene.py). A pull request from a fork keeps
its own trailers, co-author line included: only the `Signed-off-by` of each commit is
required there, by the **DCO** job.

## Supporting without coding

A ⭐ on the [repository](https://github.com/chrraj7/S-Aloha) helps other teams discover
S-Aloha: it is the simplest support. Describing your use in a
[discussion](https://github.com/chrraj7/S-Aloha/discussions), reporting a bug or talking
about the project around you counts too. For financial support, see
[Support S-Aloha](docs/sponsoring.md).
