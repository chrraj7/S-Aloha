# 2026-12-12 — Vocabulary: role names, readable audit log

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. `core/roles.js` carries the screen names of the roles; the Users and Perimeters pages
     use them (list, filter, group mapping, assignments), the technical value remaining that of
     the API;
  2. the audit log translates the field of a modification through the labels of the practice
     configurations, like a record's history, and writes a date value in the organisation's
     time; an unknown field keeps its technical name.
- **Why**: design audit of 2026-12-11, batch 7 (A20, A51). The page where roles are assigned
  did not use the names that the user reads on their console; the audit log wrote `ownerId`
  and ISO dates.
- **Rest of batch 7**, which requires decisions from the maintainer: page subtitles without
  "(ITIL)", "Off" or "Switched off", menu headings, the console's "To follow up" tile;
  and the emojis to be replaced by icons (A19).
