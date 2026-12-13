# 2026-12-12 — Style debt, ninth pass: project, assisted triage, comparison, models, links, comments

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `PartTable.jsx`, `TriageSuggestions.jsx`, `Comparison.jsx`, `StandardChanges.jsx`, `LinkedItems.jsx` and
     `Comments.jsx` (5 inline styles each) move to classes with the same values: the change in a score
     (computed colour) through `.delta.is-up` and `.delta.is-down`, a checkbox label in normal weight through
     `label.inline-check.regular`, the linked item from another perimeter through `.secondary.other-perimeter`;
  2. `core/coherence.f15.test.js`: ceilings lowered to 115 inline styles in total (112 measured) and 4 per
     file.
- **Verification**: full-page screenshots in both themes on a test stack before and after — tables
  of two projects (phases, milestones, risks, stages, add form open), comparison of two
  assessments, standard change models and their form, links of an incident, a change and a
  problem, comments of an incident and a request, assisted triage suggestions on a new
  incident; comparisons identical to the pixel; attributes other than `style` compared, none lost.
- **Why**: design audit of 2026-12-11, batch 8 (A27), continuation of #645.
