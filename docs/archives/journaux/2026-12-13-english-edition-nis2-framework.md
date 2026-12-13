# 2026-12-13 — English edition: NIS 2 framework in English (batch 5)

<sub>[← Archives](../readme.md)</sub>

- **What**: the built-in ReCyF structure is translated: `objectives.csv` (20 objectives and their pillars) and
  `requirements.csv` (28 themes), with English headers; requirement codes, targets (`EI/EE`, `EE`) and ISO
  controls do not change. The built-in version is labelled “ReCyF v2.5 of 17/03/2026 (working version)”; the
  `EnglishReferentialVersion` migration gives this label to the assessments and the framework state recorded under
  the French one. The structure import and its export use English headers (“Objective”, “Objective title”,
  “Pillar”, “Theme”, “Targets”, “ISO controls”, “Text”, “Level”); the French headers, and the French pillar names
  (“Gouvernance”, “Défense”, “Résilience”), stay readable, so the ANSSI structure imports as before. The computed
  discovery and resilience evidence (NIS-25, CAR-19) recognise the English themes and the French ones of an
  imported structure. ANSSI, CNIL and ReCyF keep their names.
- **Defect found**: the lot 1 migration had converted the pillars in the database, but the built-in file still
  gave them in French, and the start-up alignment (NIS-22) wrote them back; the import, which knows only the
  English pillars, then refused an export of the built-in structure. A new test reads the built-in structure in
  English and imports its export again (preview); it fails with the French pillars.
- **Why**: decision of the maintainer of 2026-12-13: translate NIS 2 while keeping the French authorities and
  framework.
- **Verified**: API tests of the framework, assessments and computed evidence (15, including two new ones) and
  interface tests of the compliance and regulatory notification modules, run locally (the lab node did not
  answer).
