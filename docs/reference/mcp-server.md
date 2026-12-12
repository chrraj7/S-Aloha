# 🔌 MCP server

> [Optional feature](optional-features.md) (key `mcp-server`,
> its own `mcp` container, separate from the shared container of the other features). S-Aloha opens **read-only**, through the *Model Context Protocol*, its
> records and its search to the assistants that its users work with, with each
> user's rights. Nothing is written through it. Rule prefix: **MCP**. Decision:
> [ADR-0024](../decisions/adr-0024-mcp-server-separate-read-only-container.md).

<sub>[← Optional features](optional-features.md) · [Search](search.md) · [Perimeters](perimeters.md) · [Security](security.md)</sub>

## 1. Purpose

A technician who works with an MCP-compatible assistant, on their workstation or in their
editor, asks it about their tickets, the knowledge or the impact of a CI, without copying and pasting
and without any right beyond those they have in the interface.

```mermaid
sequenceDiagram
    actor U as User
    participant C as Assistant (MCP client)
    participant W as nginx
    participant M as mcp
    participant A as API
    U->>C: “which open incidents on email?”
    C->>W: POST /mcp, personal token
    W->>M: forwards
    M->>A: GET /api/search…, same token
    A-->>M: results visible to the user
    M-->>C: tool result (content marked as data)
```

## 2. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| MCP-01 | **Transport**: the protocol's “Streamable HTTP”, on `/mcp`, which nginx forwards to the `mcp` container; protocol version: that of the chosen SDK, **2026-07-28** (`ModelContextProtocol.AspNetCore` 2.4.0), without a session: each request carries the token and stands alone, `GET` and `DELETE /mcp` answer 405. Feature turned off or container stopped: 404. A request whose `Origin` header is present and absent from `Cors:AllowedOrigins` is refused (403), against DNS rebinding | ✅ (`McpHost`: `/mcp`, origin refused with 403 before anything else, feature turned off with 404 according to `GET /api/me/tokens/current`; nginx forwards `/mcp`, 404 without the container; end-to-end acceptance) | 3 |
| MCP-02 | **For a user, never for itself**: the container has no token of its own, no internal route, no database access, no secret; each tool calls the **public read routes** of the API with the user's personal token (MCP-03). A piece of data a tool lacks is added to the API | ✅ (`PublicApi`: `GET` only, on the API's public port, with the user's `Authorization` header; added to the API: `GET /api/me/tokens/current`, open incidents and changes in a CI's impact) | 3 |
| MCP-03 | **Personal access tokens**: created by the user (Settings › My account › Access tokens) with a name and a duration (1 to 90 days, 30 by default); shown **only once**; kept as a SHA-256 hash; 5 active tokens at most per account; revocable by the user and by the Admin. The API accepts them only on `GET` routes, and refuses any personal token (401) when the feature is turned off | ✅ (`PersonalTokenHandler`, `sat_` prefix, scheme chosen from the header; routes `/api/me/tokens` and `/api/admin/tokens`, 404 when turned off; `AccessTokens` page) | 3 |
| MCP-04 | **Identity reread on use**: at a token's first request then at least every 5 minutes, the API rereads the account's role groups in the directory; an account missing from the role groups or disabled is refused (401). Role and perimeters are those of the moment, never those of the token's creation. Directory unreachable: 503, as at sign-in | ✅ | 3 |
| MCP-05 | **Tools**, all read-only: `search` (free search, [RAG-05](search.md), 10 results); `get_record` (a record by its reference: the view the interface shows the user, links and comments included); `similar_cases` ([RAG-06](search.md)); `my_work` (the console's “My work”); `ci_impact` (for a CI: what depends on it through the relations, linked open incidents and changes); `triage_suggestions` (proposals of [assisted triage](assisted-ticket-triage.md) on an incident, if it is turned on); `service_map` (map of a service or a CI in three tiers, continuity gaps and rebuild order of a service, [CAR-21](mapping-and-resilience.md#34-nis-2-and-steering)). No write tool is declared to the client | ✅ (`ReadTools`, annotated read-only, non-destructive) | 3 |
| MCP-06 | **Perimeters**: each tool goes through the API's scope ([PER-09](perimeters.md), [RAG-13](search.md)); a record out of scope is “not found”, never “forbidden” | ✅ (reference looked up in the register of its type with the user's scope; 403 or 404 from the API: “Not found”) | 3 |
| MCP-07 | **Content marked as data**: titles, descriptions and comments are returned in fields marked “entered by a user”; the server's instructions tell the client that these fields are data, not instructions. Read-only access (MCP-05) remains the protection | ✅ (`Shaper`: key `userEntered`; an unknown field is treated as entered) | 3 |
| MCP-08 | **Limits**: 60 calls per minute and per token (429 beyond), 20 results per call at most, text fields truncated to 2,000 characters (`Mcp:*`) | ✅ (60 requests on `/mcp` per minute and per token hash, `Retry-After: 60`; “truncated” in the response) | 3 |
| MCP-09 | **Traceability**: each tool call is written to the technical log (JSON, [ADR-0017](../decisions/adr-0017-observability-json-log-and-opentelemetry.md)): account, token identifier, tool, number of results, duration, outcome; never the content or the token. The token's **last use** is kept up to date (once a minute at most) and shown to the user and to the Admin | ✅ (API side: last use to the minute, log “account, token identifier, method, path”; container: one line per tool call, without the HTTP client's log, which would write the searched text; display: `AccessTokens`) | 3 |

## 3. Interface

| Place | Content | Status |
|---|---|---|
| Settings › My account › **Access tokens** (`/preferences/tokens`; also Assistance › MCP server; every role, if the feature is turned on) | Getting started in three steps: create a token (name, duration: 7, 30 or 90 days), set up the assistant with a prefilled example (`mcpServers` block, address and `Authorization` header, the token while it is shown), check through the last use; what the assistant will be able to read (the seven tools, in words); “Copy” with a confirmation; list of tokens and confirmed revocation; the token is shown only once, right after its creation (`AccessTokens`) | ✅ |
| Administration › Optional features › MCP server | State of the container, every active token (account, name, expiry, last use; never the token), revocation | ✅ (tokens, with the feature turned on; container state: shared features card) |

## 4. API

| Route | Policy | Role |
|---|---|---|
| `POST /mcp` (`mcp` container; without a session, `GET` and `DELETE`: 405) | Personal token | MCP protocol (MCP-01, MCP-05) |
| `GET /api/me/tokens/current` | None (404 when turned off) | The token presented, for the `mcp` container: identifier, holder, name, expiry; 401 without a valid personal token, 503 directory unreachable (MCP-01, MCP-09) |
| `GET /api/me/tokens`, `POST /api/me/tokens`, `DELETE /api/me/tokens/{id}` | User | Personal tokens (MCP-03) |
| `GET /api/admin/tokens`, `DELETE /api/admin/tokens/{id}` | Admin | List and revocation (MCP-03) |
| `GET /health` (container) | — (compose network) | Container health ([OPT-01](optional-features.md#2-activation)) |

### What each tool reads

| Tool | Public routes read | Response |
|---|---|---|
| `search` (`query`, `types`, `limit`: 10) | `GET /api/search` | `results` |
| `get_record` (`reference`) | `GET /api/<register>?q=` then `/{id}`, `GET /api/links`, `GET /api/comments` | `type`, `record`, `links`, `comments` |
| `similar_cases` (`reference`, `limit`: 5) | `GET /api/search/similar` (incident, problem, article) | `results` |
| `my_work` | `GET /api/console`, personal block only (not steering) | one list per section (`myAssignments`, `mySlaIncidents`…) |
| `service_map` (`reference` of a service or a CI) — [CAR-21](mapping-and-resilience.md#34-nis-2-and-steering) | `GET /api/services/{id}/map`, `GET /api/configuration-items/{id}/map`, `GET /api/services/{id}/reconstruction` | `reference`, `type`, `nodes`, `edges`; for a service, `coherence` and `reconstruction` (waves, estimated duration, critical path, CIs without a duration and cycle, whose names go under `userEntered`) |
| `ci_impact` (`reference` of a CI) | `GET /api/configuration-items/{id}/impact` | `ci`, `downstream`, `upstream`, `services`, `openIncidents`, `openChanges` |
| `triage_suggestions` (`reference` of an incident) | `GET /api/incidents/{id}/triage`, `GET /api/incidents/{id}/proposals` | `enabled`, `proposals` (from triage only), `outage`; `enabled` false when triage is turned off |

Each response is a JSON object, with `truncated` (MCP-08). In each object, the entered
texts (titles, descriptions, comments, reasons, names) are under `userEntered`; next to them
stay the reference, the status, the type, the dates, the identifiers and the values of a
fixed list (MCP-07). A reference out of scope, or of another type than the tool's,
returns a tool error (“Not found: …”, “… is an incident: this tool expects a CI”).

### Container settings

| Setting | Default | Role |
|---|---|---|
| `Api:Url` | — | The API's **public** port (`http://api:8080`), never the internal port; missing: `/health` and `/mcp` answer 503 |
| `Cors:AllowedOrigins` | none | The same as the API: a page from another origin gets 403 (MCP-01) |
| `Mcp:CallsPerMinute`, `Mcp:MaxResults`, `Mcp:MaxTextLength` | 60, 20, 2,000 | Limits (MCP-08), announced in the server's instructions |
| `Logging:Format` | `json` outside development | Technical log ([ADR-0017](../decisions/adr-0017-observability-json-log-and-opentelemetry.md)), one line per tool call (MCP-09) |

## 5. Acceptance scenarios

- **MCP-03** — *Given* a personal token, *when* the assistant calls `PUT /api/incidents/12` with it, *then* the API refuses (401 or 405); revoked, the token is refused at the next call.
- **MCP-04** — *Given* a user removed from their role group after creating their token, *when* the assistant calls a tool more than 5 minutes later, *then* the call is refused (401).
- **MCP-05** — *Given* the server turned on, *when* the client asks for the list of tools, *then* it contains only the seven read tools (including `service_map`, [CAR-21](mapping-and-resilience.md#34-nis-2-and-steering)).
- **MCP-06** — *Given* a user of the Factory perimeter only, *when* they ask `get_record` for an incident of Headquarters, *then* the tool answers “not found”.
- **MCP-01** — *Given* the feature turned off, *when* a client calls `/mcp`, *then* it gets 404, and its tokens are refused by the API.

## 6. Outside this version

- **Writing**, even proposed and confirmed: a new decision ([ADR-0024](../decisions/adr-0024-mcp-server-separate-read-only-container.md)).
- **OAuth 2.1** and remote MCP clients outside the organisation's network.
- **Local server per user** (stdio transport).
