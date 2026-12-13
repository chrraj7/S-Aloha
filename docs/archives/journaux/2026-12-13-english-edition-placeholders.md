# 2026-12-13 — English edition: form examples in English

<sub>[← Archives](../readme.md)</sub>

- **What**: the placeholder examples of four fields still used the French abbreviation "Ex.:" — the parent incident
  reference (INC-16), the CI name, the service hours (SLM-14) and the version label of an imported NIS 2 structure
  (NIS-26) — and the service hours example still read "Lun–Ven 7h–19h". They now read "E.g.:", like the other
  examples of the interface, and "Mon–Fri 7am–7pm".
- **How found**: while translating the comments of the interface (batch 7b), a scan of the interface strings for
  French characters and abbreviations.
- **Verified**: a new test reads the examples of the service and CI forms; the parent reference test expects
  "E.g.: INC-2026-0042". Both fail on the previous code.
