# 2026-12-12 — Two stacked dialogs: the keyboard and Escape go to the top one

<sub>[← Archives](../readme.md)</sub>

- **What**: `useFocusTrap` keeps the list of open dialogs; only the trap of the last one opened
  acts. `closesBox(e, ref)` says whether pressing Escape closes a dialog: it must be the top one,
  and the key must not already have been used. The confirmation, deletion and step dialogs go
  through it.
- **Why**: case reported during the verification of the focus traps PR (two active traps would
  fight over the keyboard). When replaying it on the laboratory, a second defect of the same case
  appeared: Escape closed both the palette and the step dialog it covered.
- **Verified** on the laboratory, palette opened by Ctrl K over a step dialog: 20 tabs out of 20
  in the palette; Escape closes the palette and leaves the step dialog; 20 tabs out of 20 in the
  step dialog afterwards.
