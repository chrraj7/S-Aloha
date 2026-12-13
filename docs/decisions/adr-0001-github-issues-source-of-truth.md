# ADR-0001 — GitHub Issues as the source of truth for bugs, security and the backlog

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

Until now, the points to harden and the known defects lived in the `README.md`
("Hardening points before production" section) and in the commit messages.
This approach has two flaws:

- no queryable status (open/closed, label) without rereading the file;
- a markdown table inevitably drifts from the actual state of the code.

## Decision

[GitHub Issues](https://github.com/chrraj7/S-Aloha/issues) is the source of truth
for bugs, security items and the backlog. Each open item has an issue, with
a label (`bug`, `security`, `enhancement`, `documentation`).

[`action-plan.md`](../action-plan.md) does not duplicate the issues: it carries the
**workstreams** — what calls for an intention (a new ITIL practice, the move to
EF migrations), and points to the issues that break them down.

## Consequences

- A defect found → `gh issue create --label …`; a defect fixed → the issue is
  closed with the commit reference.
- The audit findings remain written up in [`archives/`](../archives/); the issue carries the
  link to that detail rather than copying it.
- Accepted risk: the history of the issues depends on GitHub. Mitigated by the dated
  findings kept in the repository.

## Alternatives considered

- **100 % local tracking** (list in a markdown file) — set aside: it is the starting state,
  and it allows neither filtering nor status.
- **Dedicated ticketing tool** (Jira, Linear) — set aside: unjustified tooling cost for
  a project with a single decision-maker; GitHub Issues is already where the code lives.
