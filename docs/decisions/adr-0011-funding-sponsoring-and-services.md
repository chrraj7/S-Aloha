# ADR-0011 — The project is funded through sponsoring and services, starting with GitHub Sponsors

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

To last, S-Aloha needs means: maintenance time, hosting of an online demo,
development of the roadmap. The model remains 100 % AGPLv3, without a dual
licence ([ADR-0010](adr-0010-developer-certificate-of-origin.md)): selling licences is
ruled out. The community strategy
(decision D4) lists the possible channels.

## Decision

1. **GitHub Sponsors** is the first channel: one-off or recurring donations, tiers with
   benefits (name in the release notes, logo in the README and the wiki, vote on
   the roadmap, monthly call). The repository's "Sponsor" button
   (`.github/FUNDING.yml`) is published **once the maintainer's Sponsors profile is
   activated**.
2. **Open Collective** is added when a company asks for an invoice and transparent
   spending.
3. **Feature sponsoring** and a **services offer** (installation, hardening,
   training) complete it: the result of a feature sponsorship is always
   published under the AGPLv3, for everyone.

## Consequences

- No feature is reserved for sponsors: they speed up the
  roadmap, they do not buy it.
- The benefits are public and identical for everyone at the same tier.
- Activating Sponsors requires bank and tax details from the maintainer: it is
  a step outside the repository (action plan C6).

## Alternatives considered

- **Open Collective first** — postponed: a fiscal host and management fees
  for a project with no sponsor yet; GitHub Sponsors is where the
  developers already are.
- **Open core** (closed paid features) — set aside: contrary to the project's AGPLv3
  and to the choice of the DCO.
- **Donations only, without benefits** — set aside: a company more easily justifies
  a sponsorship that brings it visibility.

## Addendum — 2026-10-06

The community strategy has become an internal document: the link that led to it in the
context above is removed. The channels and benefits adopted are presented
publicly in [Sponsor S-Aloha](../sponsoring.md). The decision is unchanged.

## Addendum — 2026-12-12

The maintainer's GitHub Sponsors profile is active and `.github/FUNDING.yml` is published.
The use of **Open Collective** is set aside: **GitHub Sponsors** already covers the one-off
and recurring donations of organisations with automatic generation of accounting
receipts, without multiplying platforms or fiscal hosting fees. The page
[Sponsor S-Aloha](../sponsoring.md) is updated accordingly.
