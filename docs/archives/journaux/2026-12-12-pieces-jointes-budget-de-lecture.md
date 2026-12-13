# 2026-12-12 — Attachments: the XML reading ceiling applies to the whole file

<sub>[← Archives](../readme.md)</sub>

- **What**: text extraction from an Office Open XML attachment (docx, xlsx, pptx) counts the reading of
  all its parts against a single budget of 20 million (RAG-12: "at most 20 million characters per document").
  Once the budget is used up, reading stops and the text already extracted is kept. Before, the ceiling applied to each part
  of the archive, up to 500 parts.
- **Why**: the rule bounds the cost of an uploaded file, not that of each of its slides or sheets;
  indexing a record rereads its attachments on every pass.
- **Test**: `AttachmentTextBudgetTests`, without database or API —
  `RAG_12_le_plafond_de_lecture_vaut_pour_le_fichier_entier` (six slides of 6 million characters: the
  first three are read, the fourth is cut) and `RAG_12_une_presentation_ordinaire_est_lue_en_entier`
  (twelve slides, text and order unchanged).
- **Documentation**: changelog note; the wording of RAG-12 does not change.
- **Commit**: attachments, reading budget per file
