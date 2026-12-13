# ADR-0017 — Observability: JSON log, optional OpenTelemetry

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-19
- **Status**: accepted on 2026-10-19
- **Decision-maker**: Leipa

## Context

The API writes ASP.NET Core's default text log; no structured log, traces or
metrics ([audit of 2026-10-16](../archives/audit-code-2026-10-16.md) § 10, workstream O2 of the
[action plan](../action-plan.md)). In operation (Docker, Kubernetes), the log is read by
a collector (Loki, ELK, `kubectl logs`) that expects one JSON line per event; slow
or failing calls (directory, embeddings, discovery) can only be diagnosed blindly.

## Decision

1. **JSON log** on standard output outside development (one line per event,
   UTC timestamp, level, category, message, exception, scopes); readable text in
   development. Setting `Logging:Format` (`json` or `text`) to force one or the other.
2. **Correlation**: each line of a request carries the trace identifier (W3C
   `traceparent`), returned to the client in the response's `traceparent` header; an incident
   reported by a user can be found in the log.
3. **Optional OpenTelemetry**: traces and metrics (incoming HTTP requests, outgoing HTTP
   calls, PostgreSQL, directory, discovery, notifications, embeddings) exported over OTLP
   **only if** `OTEL_EXPORTER_OTLP_ENDPOINT` is set; without a collector, nothing is
   sent or kept.
4. Never a secret nor personal data beyond the account identifier in the
   log and the traces (passwords, tokens, vault secrets, content of the records excluded).

## Consequences

- Dependencies: official OpenTelemetry packages (.NET and Npgsql), pinned versions.
- Explicit instrumentation of S-Aloha's own calls (`ActivitySource` and `Meter`
  "SAloha").
- Operations documentation: log format, OpenTelemetry variables.

## Alternatives considered

- **JSON log only** — set aside: the slowness of the directory or of the discovery stays
  invisible.
- **Serilog or another logging framework** — set aside: the JSON formatter built into .NET
  is enough and adds no dependency.
