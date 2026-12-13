# 2026-12-13 — English edition: French words shared with English

- **What**: about 80 strings left in French because they are also English dictionary words (“Tableau”, “Lecture”,
  “Plus”, “Accords”, “Fin”, “Client”…), which the dictionary-based detection of batches 2 and 3 skipped. Found by
  comparing the strings of `pub/en` with those of the fork point 8450139: a string unchanged since the French version is a
  candidate, then checked by hand (stored values such as `Note` or the audit actions stay). Two of them broke behaviour:
  an article no longer opened on its reading tab (`defaultTab: 'Lecture'` after the tab was renamed “Reading” in #677)
  and a project no longer opened on its board. The site's home page (`docs/assets/site/accueil.html`), missed by batch 6,
  is translated, and its quick start builds the English edition like the README.
- **Left**: the NIS 2 import headers (batch 5), the sample secrets `CHANGEZ-…` (tied to the compose files), the agent's
  protection entropy (changing it would make enrolled agents lose their identity), test names and comments (batch 7).
- **Tests**: new assertions on the default tabs of an article and a project, the channel message, the CI attribute labels
  and the perimeter counts; each fails on `pub/en` before the fix.
