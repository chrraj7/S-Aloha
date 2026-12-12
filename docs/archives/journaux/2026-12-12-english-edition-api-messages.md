# 2026-12-12 — English edition: API messages in English

- **What**: batch 2 of the English edition. About 1,300 strings of the API and of the MCP server move from French
  to English (British spelling): error and validation messages, notifications and the email digest, audit labels and
  values, CSV export headers (audit log, rebuild plan), platform health, the frozen discovery and resilience
  evidence, feature settings labels, the MCP server's instructions, tool titles and descriptions. Number and date
  formats inside these texts use `en-GB` instead of `fr-FR`. Internal codes that change with them: the incident
  filter `sla=at-risk`, the map relation "Supports", the continuity gap `rto-missing`, new attachment and trial
  object keys under `attachments/` and `trial/` (stored keys of existing attachments are unchanged). The interface
  follows where it compares an API text: the framework source "Imported", the health components "Container …"
  and "Feature: …", the major incident review heading.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English), after the stored
  values (batch 1).
- **Files**: `backend/` (controllers, models, notifications, audit, evidence, platform), `features/SAloha.Mcp/`,
  the API, feature and interface tests that check these messages, `frontend/src/modules/registry.js`,
  `ReferentialSettings.jsx`, `Health.jsx`, `AssistedDraft.jsx`.
- **Documentation**: a note in `changelog.d/`. Left for later batches: the NIS 2 framework texts and the header
  synonyms of its import (batch 5), the language model's prompts and the features container's own messages
  (batch 4), the inventory agent, the sample secret values, the record reference prefixes (`AMI`, `EVA`…).
- **Commit**: English edition, batch 2.
