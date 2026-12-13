# 2026-12-12 — Style debt, sixth pass: requests, catalogue, project, platform

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `RequestDetail.jsx` (10 inline styles), `RequestCatalog.jsx` (9), `Overview.jsx` (7) and
     `PlatformSettings.jsx` (7) move to classes with the same values: `.heading-tight`,
     `.heading-spaced` and `label.inline-check` utilities (checkbox and its label on one line, a
     pattern repeated in several screens); component classes for the requalification, tasks and
     satisfaction of a request and the tasks of a catalogue model;
  2. `core/coherence.f15.test.js`: ceiling lowered to 195 inline styles in total (193 measured).
- **Verification**: full-page screenshots in both themes on a test stack before and after —
  three requests and their tasks, catalogue management and its form open with a task, four
  projects (including a hybrid one and a PRINCE2 one with its business case), the platform
  settings; the 22 comparisons are identical to the pixel; attributes other than `style` compared,
  none lost. Not visible for lack of data: the satisfaction survey (no closed request).
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #642.
