# 2026-12-13 — English edition: comments of the API in English (batch 7a)

<sub>[← Archives](../readme.md)</sub>

- **What**: every French comment of `backend/` translated (about 1,900 blocks: XML documentation, line and trailing
  comments, migrations included; Designer files have none). Rule identifiers (INC-…, CFG-…), code spans and quoted
  values follow the English edition's code (statuses, relationship types, origins such as "Assisted ticket triage").
  Two comments still named the "french" full-text configuration (`AppDbContext`, `HybridSearch`): they now say
  "english" (RAG-05). No code changes.
- **How**: comment blocks extracted with their exact position, translated, applied back after checking that the
  original text had not moved; a second pass by dictionary found the short comments the first one had missed
  ("// Socle", "Un compte").
- **Noticed**: `ConsoleController.Elapsed` wrote "2 j 3 h" (French "jours") in an API response; fixed by #695
  with its test.
- **Verified**: `dotnet build` of the API after each batch; no French comment line left in `backend/` apart from
  French data quoted on purpose (the ANSSI headers, the French values of the migrations).
