# 2026-11-30 — F15 step 1a: labels linked to their fields, file with the keyboard

<sub>[← Archives](../readme.md)</sub>

- **What**: step 1a of workstream F15 (#449). The interface's 75 orphan labels
  (`<label>` without a designated control, sixteen files) are linked to their field through `htmlFor` and an
  identifier drawn from `useId`, or become the title of a group of controls
  (`.field-label`); `RecordForm` adds `aria-required` and links the help through
  `aria-describedby`; `DirectoryPicker`, `CategoryInput` and `ServiceSelect` receive
  the label's identifier. “Attach a file” and “Import oui.csv” become real
  buttons that open the hidden file field. The “×” buttons say what they remove; the
  link-by-reference field has a label.
- **Why**: findings 44 (high), 45 (medium) and 46 (high) of
  the [audit of the pages' content](../audit-contenus-2026-11-30.md): no creation or
  record field had an accessible name, and a file could not be attached with the keyboard.
- **Proof**: `Accessibilite.test.jsx` (no orphan label in the code, field of the
  common form named with its requirement and its help, focusable attachment button
  that opens the picker, accessible names of the remove buttons); complete Vitest suite
  (276 tests) and build of the interface green.
- **Files**: `frontend/src/core/components/RecordForm.jsx`, `Attachments.jsx`,
  `LinkedItems.jsx`, `Comments.jsx`, `DirectoryPicker.jsx`, `CategoryInput.jsx`,
  `ServiceSelect.jsx`, and the forms of problems, discovery, perimeters,
  incidents, articles, the request catalogue and the staging area
- **Documentation**: `docs/reference/frontend.md` (§ Design, Accessibility), action plan
  (step 1a)
- **Commit**: F15 step 1a
