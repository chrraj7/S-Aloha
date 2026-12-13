# 2026-12-12 — Style debt, first pass: aliases, sizes, identifiers, ceiling

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. the historical aliases (`--muted`, `--danger`, `--line`: 43 uses; `--ink`, `--blue`,
     `--blue-soft`, `--ok`, `--warn`: none) are replaced by the token they designated, then
     removed from `:root`;
  2. the 26 inline `fontSize: 13` become `var(--fs-sm)` (13 px: same rendering);
  3. the fixed identifiers of six components (change models, request catalogue, staging area,
     preferences, confirmation dialog, step and perimeter dialogs) come from `useId`;
  4. preferences: the help of each email mode is no longer a `<small>` in an already reduced
     block (10.8 px), but a help text at the common size;
  5. `core/coherence.f15.test.js` refuses the return of the aliases and of pixel sizes, and caps
     the inline styles: 400 in total (389 measured), 25 per file.
- **Why**: design audit of 2026-12-11, batch 8 (A27, A55): three written rules (tokens, aliases,
  `useId`) were not upheld by the old code.
- **Limit of this pass**: only replacements with identical rendering were made. Moving the inline
  styles to classes (problem record, discovery, CI record, framework, questionnaire, staging
  asset) requires comparing screenshots before and after: it will come in passes, lowering the
  ceiling each time.
