# 2026-12-13 — English edition: the interface tests in English (batch 7d)

<sub>[← Archives](../readme.md)</sub>

- **What**: the 147 test files of the interface — 579 titles (`describe`, `it`, `it.each`) and 295 comment blocks
  translated. Titles keep their rule identifier first ("INC-16: attaches an incident to its parent by the
  reference"); quoted labels follow the English screens ("Take on", "Mark as sent…", "+ New model").
- **Unchanged**: the test data (a few French names stay as data, such as the "Messagerie" service or the
  "Imprimantes" category) and every assertion; URL parameters that the code still names in French (`nouveau`,
  `du`) are quoted as they are.
- **How**: titles extracted from their string literal with their quote, translated as plain text and written back
  with a quote that needs no escape; comments with the batch 7b tools.
- **Verified**: the whole interface suite, 148 files and 582 tests, passes; no French title or comment left apart from
  names.
