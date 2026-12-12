# 2026-12-12 — English edition: assisted features in English

- **What**: batch 4a of the English edition. The `features` container works in English (British spelling):
  the instructions sent to the language model for the assisted CMDB (rename, normalise, reclassify,
  criticality, merge, relate, staging area help), assisted drafting (article, major incident review) and the
  connection test; the response schemas (`proposals`, `reason`, `name`, `field`, `value`, `keep`, `duplicate`,
  `target`, `asset`; `title`, `summary`, `content`, `keywords`, `review`); the data sent about a CI or an asset
  (`name`, `environment`, `operatingSystem`, `vendor`, `model`); the review headings; the sources of a draft
  (labels, timeline lines); the triage reasons and probable outage reasons; the refusal, failure and log
  messages. The pseudonymisation tokens become `HOST_n`, `SERIAL_n`, `ACCOUNT_n`, `EMAIL_n`. The fact check
  (RED-07) reads English drafts: “at” between a date and a time, a colon after a time, spelled English months
  in both orders, “am”, “pm”, “o'clock”, “hours”. The words too common to bring two CI names together are
  English. The drafting and CMDB prompt versions move to 2, so the traces tell the two editions apart. The
  language model test is traced under the task name `test`; the `EnglishEssayTask` migration renames the
  existing traces.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English); a model asked in
  French answers in French, and the reasons it writes are shown to the user.
- **Not in this batch**: the calibration datasets (`demo/donnees/*.json`) and the demo loader stay in French
  until batch 4b; the calibration tests still pass on them. The sample secrets (`CHANGEZ-…`) and the record
  reference prefixes (`AMI-`, `EVA-`, `DRG-`) wait for the maintainer's decision.
- **Files**: `features/SAloha.Features/` (AssistedCmdb, AssistedDrafting, TicketTriage, LanguageModel, Host),
  `backend/Core/Features/LanguageModel.cs` (test task name), `backend/Core/Data/Migrations/`
  (`EnglishEssayTask`), `tests/SAloha.Features.Tests/` (keys, tokens, English draft and source samples).
- **Documentation**: `docs/reference/redaction-assistee.md` (headings, forms, warnings),
  `fonctionnalites-optionnelles.md` (tokens, test task), `tri-assiste-des-tickets.md` (reasons),
  `glossaire.md` (tokens), `base-de-donnees.md` (migration); a note in `changelog.d/`.
- **Tests**: features 99/99, API 569/569.
- **Commit**: English edition, batch 4a.
