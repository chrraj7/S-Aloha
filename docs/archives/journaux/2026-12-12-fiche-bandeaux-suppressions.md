# 2026-12-12 — Records: banners with a tone, deletions in red, lists within their frame

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. a notice without a tone (`.notice` alone) takes that of an information notice; the
     "Probable outage" banner is red as long as the parent incident is not major, amber
     afterwards, and its statuses go through `StatusBadge`; the notices of the optional features,
     the language model, the access tokens and reporting declare their tone;
  2. deletions and removals in a row of actions are outlined in red (`btn ghost
     danger`): analysis and action of a problem, link, CI relationship, perimeter assignment,
     comment, project object;
  3. a content list (without a class, or `.small`) keeps a 20 px indent.
- **Why**: design audit of 2026-12-11 (A10, A11, A13). The most urgent box in the application was
  the only one without an alert colour, with a one-pixel frame and statuses in bare bold;
  "Delete" had the blue outline of "Create a change"; the general reset of margins left the
  bullets outside their block.
- **Verified** on the laboratory: amber-toned banner with its four statuses as badges; deletions
  in red on three tabs of a problem; on ten pages, no bulleted list without an indent, no list
  without bullets that had picked one up (the console picked one up on the first attempt: the
  rule is limited to content lists).
- **Not done**: no confirmation added to reversible removals (link, relationship, assignment),
  which can be redone in one gesture.
