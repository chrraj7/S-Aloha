# ADR-0004 — We keep the .NET / React / PostgreSQL stack

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The move to the S-Aloha platform ([ADR-0003](adr-0003-modular-platform-by-itil-practice.md))
and the visual redesign ([ADR-0005](adr-0005-token-based-visual-language-in-native-css.md)) raised
the question of a rewrite on an end-to-end JavaScript stack: Next.js,
Fastify, Drizzle, Tailwind, Kubernetes deployment.

The stack in place is: ASP.NET Core 8 + Entity Framework Core, React 18 + Vite,
PostgreSQL 16, on-premises Active Directory authentication (LDAP → JWT), Docker
Compose deployment. It works, and the deployment target is an on-premises enterprise IT estate, backed
by an Active Directory.

## Decision

**We keep the existing stack.** The redesign covers the organisation of the code, the
documentation and the design, not the technologies.

## Consequences

- The modular restructuring is done with the stack unchanged: API routes, schema and
  dependencies unchanged.
- The new design is built in native CSS with tokens, without a CSS framework — see
  [`frontend.md`](../reference/frontend.md#design).

## Alternatives considered

- **Next.js / Fastify / Drizzle / Tailwind / Kubernetes rewrite** — set aside: complete
  rewrite of an application that works, with no functional benefit; loss of
  the native .NET integration with Active Directory; Kubernetes is oversized for an
  on-premises deployment of three containers.
- **Add Tailwind alone to the Vite frontend** — set aside: one more build dependency
  for CSS already organised in tokens; the existing pages use inline styles
  and home-made classes that would have had to be rewritten.
