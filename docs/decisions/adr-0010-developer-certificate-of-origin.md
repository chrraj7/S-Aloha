# ADR-0010 — Contributions are signed off under the Developer Certificate of Origin, without assignment of rights

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The project is opening up to outside contributions. The legal framework of contributions must be decided **before the first
of them**: this choice cannot be made up for later, because
changing the licence afterwards requires the agreement of each contributor
([ADR-0006](adr-0006-agplv3-licence.md)). Two models exist:

- **DCO** (*Developer Certificate of Origin*): the contributor certifies, through a
  `Signed-off-by` line in each commit, that they have the right to submit their code under the
  project's licence. They remain the holder of their rights.
- **CLA** (*Contributor License Agreement*): the contributor signs an agreement that assigns or
  broadly grants their rights to the maintainer, which in particular allows a commercial **dual
  licence**.

## Decision

S-Aloha adopts the **DCO 1.1**. Each commit carries `Signed-off-by` (`git commit -s`).
No CLA, no assignment of rights. The model remains **100 % AGPLv3**.

## Consequences

- Contributing requires no legal step: an option of `git commit`.
  The [contributing guide](../../CONTRIBUTING.md) and the pull request template
  remind it.
- The project **gives up a commercial dual licence**: the code of outside
  contributors can only be distributed under the AGPLv3 (or a later version). The
  funding therefore relies on sponsoring and services
  ([ADR-0011](adr-0011-funding-sponsoring-and-services.md)), not on selling
  licences.
- Verification: at the review of each pull request; an automatic check
  (GitHub's DCO app or a CI check) may be added.

## Alternatives considered

- **CLA** — set aside: slows contributions down (prior signature, distrust of an
  assignment of rights) and only serves a dual licence model that the project does not adopt.
- **No framework** — set aside: nothing attests that the contributor had the right to
  submit their code (employer's code, copied code).

## Addendum — 2026-10-06

The automatic check is in place: the CI's **DCO** job, required to merge
into `main` (`.github/workflows/ci.yml`). It refuses any commit of a pull request whose
`Signed-off-by` does not match the author's address; the commits of bots
(Dependabot) are exempt. The decision is unchanged.
