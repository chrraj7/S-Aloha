# ADR-0024 — MCP server: separate container, read-only, personal tokens

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-23
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The *Model Context Protocol* (MCP) lets an assistant (the MCP client) call
tools and read resources that a server exposes to it. An S-Aloha MCP server
would let a technician query their tickets, the knowledge or the impact of a CI
from the assistant they already use, without copy-pasting.

[ADR-0022](adr-0022-pgvector-similarity-in-postgresql.md) planned it after
v1.0.0; decision of 2026-11-23: it is delivered **before** the stable version, as an
optional feature ([ADR-0023](adr-0023-optional-features-and-language-model.md)).

Three constraints:

- **The text of the tickets is written by any user** and read by
  the assistant. An instruction slipped into a description can divert a
  manager's assistant: with write tools, a simple user would act with the rights
  of another (indirect injection).
- **The identity comes from AD** and the session is a token in an HttpOnly cookie
  ([ADR-0018](adr-0018-token-in-httponly-cookie-and-csp.md)): an MCP client cannot
  use it, and S-Aloha has no OAuth authorisation server, which the MCP
  specification provides for the HTTP transport.
- **The rights per perimeter** ([ADR-0014](adr-0014-perimeters-rights-scopes.md)) are
  applied by the API, route by route: redoing them elsewhere would make them diverge.

## Decision

1. **A dedicated container**, `mcp`, separate from the shared container of the optional
   features ([ADR-0023](adr-0023-optional-features-and-language-model.md)):
   built from the repository, placed in its own compose profile, started or not by
   the operator. nginx forwards `/mcp` to it. Unlike the shared container, it always acts
   **on behalf of a user**: it has no container token, no internal route, no
   database access, no secret. It calls the API's public routes (`http://api:8080/api/…`)
   with the user's personal token, so that the perimeters, the DTO views
   ([ADR-0016](adr-0016-api-responses-as-dtos.md)) and the search are those of the API.
   A piece of data a tool lacks is added to the API, never to the container.
2. **Read-only**: no tool writes, not even through a suggestion. Writing will require
   a new decision.
3. **Personal access tokens**: created by the user, shown only once,
   kept as a fingerprint, with a limited lifetime and revocable by the user and by the Admin.
   The API accepts them on its **read** routes only (`GET`); the role and the
   perimeters are re-read from the directory on use, not frozen at the token's creation.
4. **Optional feature** `mcp-server`: switched off, the API refuses personal
   tokens and the container serves nothing.
5. **Content flagged as data**: the texts entered by users are returned
   in fields marked as such, and the server tells the client that they are not
   instructions. The real protection remains the read-only design.
6. **SDK**: the protocol's official C# SDK, qualified when added (stable version,
   licence compatible with the [AGPLv3](adr-0006-agplv3-licence.md)) by the check of
   added dependencies.

Specification: [MCP server](../reference/mcp-server.md).

## Consequences

- One more image and one more test project, with the shared container of
  [ADR-0023](adr-0023-optional-features-and-language-model.md): the CI
  changes (workflows), which requires the maintainer's agreement (`outillage` label).
- A personal tokens table and one more authentication scheme in the API
  (sensitive paths); the MCP server carries no data to back up.
- Each tool call makes at least one round trip to the API: a few milliseconds
  on the compose network, with no effect for an assistant.
- [Security](../reference/security.md) (exposed surface) and [operations](../reference/operations.md)
  will describe the container at its delivery.

## Alternatives considered

- **MCP server inside the API's process** (`/mcp`) — set aside by the maintainer: the
  optional features run outside the API
  ([ADR-0023](adr-0023-optional-features-and-language-model.md)); one more SDK
  in the web process would be one more surface in the API itself.
- **MCP server in the shared features container** — set aside: see
  [ADR-0023](adr-0023-optional-features-and-language-model.md) (the
  exposed process would hold the shared container's token).
- **Container token and internal routes**, like the other features — set aside:
  the container would then see all perimeters, and would have to redo the filtering for each
  user.
- **Container with direct database access** — set aside: it would have to redo the perimeters
  and the API's views.
- **OAuth 2.1** — set aside for this version: an authorisation server in front of
  AD would be needed. To be reconsidered if remote MCP clients ask for it.
- **Local server per user** (stdio transport, binary installed on the workstation) —
  set aside: a binary to distribute and sign for each system, like the discovery's nomadic agent,
  still to be decided.
- **Write tools with confirmation** — set aside for this version: indirect
  injection targets precisely the user who confirms.
- **Reusing the session token** (`returnToken`) — set aside: not revocable one by one,
  it carries all the user's rights, writing included.
