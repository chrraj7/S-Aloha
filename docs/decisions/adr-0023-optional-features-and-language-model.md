# ADR-0023 — Optional features: a shared container, separate from the core functions, switched on by the Admin; language model through a single connector

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-23
- **Status**: accepted — revisits the principle of [ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md), which set aside sending data outside the IT estate (alternative "service hosted by a third party"), for the language model only
- **Decision-maker**: Leipa

## Context

Three features must join S-Aloha before the first stable version
(decision of 2026-11-23): **assisted ticket triage**, the **assisted CMDB** and the
**MCP server**. They do not serve every organisation. Some require
resources (language model, embeddings service) or open a new surface:
each must be able to be switched on or off by the Admin, in the console, without
reinstalling. The maintainer set a principle: **the optional features, present and
future, are hosted and run in a shared container, separate from the core
functions**; only the MCP server has its own. An outage, a load or a flaw in an
optional feature must not reach the API.

Today, an optional component is set in two ways: through the API's configuration
(`Embeddings:Url`, [ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md)),
or in the console (SMTP and storage, [ADR-0020](adr-0020-configurable-s3-attachments-and-smtp.md)).
Nothing tells the interface that a capability is absent, and nothing prevents the API from serving
a route of a switched-off capability.

The first drafts considered plug-ins loaded on the fly into the API and one
connector per model provider. The ITIL practices remain a compiled modular
monolith ([ADR-0003](adr-0003-modular-platform-by-itil-practice.md)), and this
decision changes nothing there: the optional features are not practices.
They are **satellites** of the API.

[ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md) set aside a service
hosted by a third party, because the data of the incidents and problems would leave the IT estate.
An organisation without a suitable compute server could then not use the assisted
CMDB; others have already chosen a hosted model provider and entered it in
their record of processing activities. The maintainer decided on 2026-11-23: the hosted model
is **allowed**, and it is up to the Admin to choose, according to their organisation's policy.

## Decision

1. **A shared container, `features`**, for all the optional features,
   today's (assisted ticket triage, assisted CMDB) as well as those to come:
   a .NET project separate from the API ([ADR-0004](adr-0004-keep-the-dotnet-react-stack.md)),
   an image, a compose profile that the operator starts or not. Each feature
   is a module in it that the Admin switches on separately; a switched-off feature does not run there.
   The container does not touch the database: it talks only to the API, and to the services that
   its features need (embeddings service, language model). The **MCP
   server** has its own container, `mcp` ([ADR-0024](adr-0024-mcp-server-separate-read-only-container.md)).
2. **The API keeps the core, and the core alone**: the list of features and their state,
   the activation by the Admin, the storage (suggestions, requested analyses, settings) and
   the decision on suggestions, the audit log, and the thin routes that expose a
   feature to users (relays to the container, reads). The **calculation** of a
   feature (vote, correlation, calls to the model, MCP tools) runs in its
   container, never in the API.
3. **A single contract between the API and the `features` container**:
   - **internal routes** on a port of the API that nginx does not relay, each call
     authenticated by the container's token, which opens only the routes of the
     switched-on features;
   - an **event feed** (incident created, CI changed, discovery job finished…)
     that the container reads at its own pace with a cursor: stopped, it catches up,
     and the API never waits;
   - **reads** that return the same views as the public API
     ([ADR-0016](adr-0016-api-responses-as-dtos.md)), within the user's perimeters
     when the call is made on their behalf ([ADR-0014](adr-0014-perimeters-rights-scopes.md));
   - **suggestions**: the only write allowed to the container;
   - rare calls from the API to the container (suggestions while typing), bounded by a
     short timeout and never blocking.

   The MCP server does not use this contract: it acts on behalf of a user, with the user's personal
   token, on the public read routes
   ([ADR-0024](adr-0024-mcp-server-separate-read-only-container.md)).
4. **The Admin switches on or off**, in Administration › Optional features. A
   feature is switched on only if its container answers, recognises the token and
   declares it among its own (its version contains it). Each change is recorded in the
   audit log.
5. **Switched off, a feature is absent**: the API answers 404 on its routes, refuses
   the container the routes and events of that feature; the interface does not
   show it (it reads the list of active features, `GET /api/features`). The
   suggestions already produced stay in the database and reappear on reactivation.
6. **A suggestion is never applied on its own**: it is decided by a user
   who has the right to change the target record. The application goes through the practice's
   normal path: all its rules apply. The audit log keeps the
   **origin** of each change (manual entry, assisted ticket triage, assisted CMDB).
7. **A single language model connector**, in the `features` container, shared
   by the features that need it: the chat completion format `POST …/v1/chat/completions`,
   spoken by the common inference servers (Ollama, vLLM, LocalAI, llama.cpp) and
   most hosted offers. Address, model and key (encrypted by the vault) are set
   in the console, like the SMTP ([ADR-0020](adr-0020-configurable-s3-attachments-and-smtp.md));
   the container receives them through an internal route. The response is validated against a JSON
   schema; a non-conforming response is discarded.
8. **Model on-premises or hosted: at the Admin's choice**. The Admin declares the location
   of the model. An address that resolves outside the private ranges is accepted only if
   the Admin has declared the model "hosted outside the IT estate" and confirmed this choice. The console
   then shows it permanently, and the audit log records the declaration. In all
   cases, only the data useful to the task leave, **pseudonymised** (addresses,
   hostnames, serial numbers, accounts replaced by stable tokens and restored on
   return); no vault secret is ever sent.
9. **The embeddings service does not change**: it stays local
   ([ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md)), and the search
   index still contains only validated content. Assisted ticket triage keeps
   its own index of open incidents, in the `features` container. The embeddings
   service keeps its container: the search, a core function, depends on it.

Specification: [optional features](../reference/optional-features.md),
[assisted ticket triage](../reference/assisted-ticket-triage.md),
[assisted CMDB](../reference/assisted-cmdb.md).

## Consequences

- Two more images to build and publish (`features`, `mcp`), and their test
  projects: the CI changes (workflows), which requires the maintainer's agreement (`outillage`
  label). A future feature requires neither an image nor an additional profile.
- The shared container is a shared point of failure: stopped, it suspends all the
  optional features, never the core functions. Inside, each
  feature has its work queue, so that a long analysis does not delay
  another.
- In the API: the list of features, the suggestions table, the event
  feed, an `Origin` column in the audit log (migration; the existing rows
  are "Manual"), the language model settings, a second listening
  port for the internal routes and a container authentication scheme
  (sensitive paths).
- A secret for the `features` container, supplied by the environment to the API and the
  container; a sample value is refused outside the demo mode, like the
  other secrets.
- Each feature is tested **switched on and off** (404 when it is switched off).
  The containers are tested against a simulated API, and the connector against a fake
  model server: no real model in the CI.
- An organisation that chooses a hosted model enters it in its record of processing
  activities (GDPR); the console reminds it. S-Aloha promises no more than the
  pseudonymisation and minimisation it applies.
- The documentation names no hosted offer; the examples use local
  servers.
- Workstream F14 of the [action plan](../action-plan.md) precedes the stable version, which
  waits for its delivery.

## Alternatives considered

- **Features inside the API's process**, switched on by a toggle — set aside
  by the maintainer: an outage or a load of an optional feature
  would reach the core functions.
- **One container per feature** — set aside by the maintainer: as many images,
  secrets and profiles as features; activation by the Admin is enough to
  run only the wanted features.
- **The MCP server in the shared container** — set aside: it is exposed to clients by
  nginx and acts on behalf of users, whereas the shared container acts on its own behalf
  on the internal port; together, the exposed process would hold the container's token.
- **The embeddings service in the shared container** — set aside: the search, a core
  function, depends on it even when no optional feature is switched on; the core
  would depend on an optional container, and one container would carry two processes with
  different update cycles and memory caps (model server and
  .NET application).
- **Plug-ins loaded on the fly** (assemblies dropped into a folder) — set aside: running
  third-party code inside the API's process, contrary to [ADR-0003](adr-0003-modular-platform-by-itil-practice.md).
- **Containers with direct database access** — set aside: they would have to redo the
  perimeters, the views and the rules of the API, which would diverge.
- **Events pushed by the API** (call to the container at each save) —
  set aside: a stopped container would lose events, and the API would wait for its responses.
- **One connector per provider** — set aside: as many clients to maintain, while a
  common format covers the local servers and most offers.
- **Cap set by the operator in the configuration** (forbidding a hosted model
  whatever the Admin's choice) — set aside by the maintainer: the choice belongs to
  the organisation, which expresses it through its Admin.
- **Hosted model forbidden without exception** (ADR-0013 as it was) — set aside: it would close
  the assisted CMDB to organisations without a compute server.
