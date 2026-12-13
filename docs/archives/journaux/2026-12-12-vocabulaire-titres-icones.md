# 2026-12-12 — Vocabulary: subtitles, menu titles, "Switched off", icons

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. the subtitles of eight registers (incidents, requests, problems, changes, CI register,
     service catalogue, agreements, knowledge) say what is done on the page and no longer end
     with "(ITIL)";
  2. the "CI register" and "Agreements (SLA)" pages carry the label of their menu entry (they
     were titled "Configuration" and "Service level agreements");
  3. Optional features: the API's "Off" state reads "Switched off", the button
     "Switch off"; the container details (message, version, triage index) are collapsed under
     "Technical details", open when the feature is unavailable;
  4. mail: the recipient of the test email has a visible label, the "Modified on…" mention is no
     longer stuck to the button;
  5. console: a "To follow up (n)" link under the tiles leads to the group at the bottom of the
     page; the title of a truncated row stays whole in a tooltip;
  6. the emojis (person, group, hourglass, snowflake, box, warning) give way to the icons of the
     set (`AssigneeIcon`, `IconClock`, `IconFreeze`, `IconBox`, `IconIncident`).
- **Why**: design audit of 2026-12-11, batch 7 (A19, A26, A30, A31, A54), on three decisions of
  the maintainer of 2026-12-12 (#591): "Switched off" everywhere, the title follows the menu,
  a link rather than a fifth tile.
- **Not changed**: the API keeps the "Off" state and the wording of OPT-04; the title "My
  preferences" is that of the link in the account menu; the service mapping inconsistency sign
  (`map.css`) will be taken up along with service mapping.
