# 2026-12-11 — Accessibility of the shell: focus of dialogs, tab title, mobile bar

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. common **focus trap** (`core/useFocusTrap.js`) for the confirmation, deletion,
     step and change-of-perimeter dialogs, the “Go to” palette and the navigation
     drawer;
  2. **title of the browser tab**: the title of the open page, read from its `h1`, before
     the organisation's name; “My console” for the console, whose title is a greeting;
  3. the **“⋯ More”** menu of a record closes with Escape (the focus returns to its button) or
     with a click elsewhere;
  4. **mobile bar**: buttons of 44 × 44 px, icons unchanged;
  5. `prefers-reduced-motion`: animations and transitions switched off.
- **Why**: design audit of the day. Step dialog open, twenty tab presses: the focus
  was outside the dialog 19 times out of 20, whereas it announces itself as modal. The browser tab
  was called “S-Aloha” on every page: several open records could not be told
  apart, nor in the history. The menu that carries “Delete…” stayed open over the
  record. The buttons of the mobile bar were 15 to 18 px, sign-out stuck to the bell.
- **Choices**: a focus trap hook rather than the `<dialog>` element (the dialogs keep
  their structure and their tests); the title read from the `h1` by the shell rather than a call in
  each page (some fifty), which also covers the pages to come.
- **Checked** on the laboratory, without writing anything there: step dialog, 20 tab presses out of 20 in
  the dialog; drawer, 40 out of 40; “More” menu closed after Escape and after a click elsewhere;
  four buttons of 44 × 44 px at 390 px, without overflow; tab titles of six pages.
