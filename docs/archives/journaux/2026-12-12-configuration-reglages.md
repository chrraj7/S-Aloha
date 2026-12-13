# 2026-12-12 — Configuration: inventory, rebuild, naming convention, discovery

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. inventory: a tile without a filter ("Hardware assets", "Applications" when everything is
     governed) opens its tab without looking pressed; a warranty or support marked "Not
     specified" is written in grey, the badge being kept for what requires an action;
  2. Rebuild tab of a CI: the record reads as `.record-fields`; the date, the result and the
     comment of a restore test have a visible label, in a grid;
  3. naming convention: the description and examples areas grow with their text (twelve lines
     at most); the save bar moves to the bottom, pinned to the screen;
  4. network discovery: with no scan task, only the empty state carries the creation button.
- **Why**: design audit of 2026-12-11, batch 11 (A40, A43, A48, A49).
- **Not changed**: the inventory filters (taken up by the labelled filters PR), the rules of the
  rebuild record, the API.
