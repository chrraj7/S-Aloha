# 2026-12-12 — English edition: frontend page in English

- **What**: batch 6f of the English edition. The frontend reference page (920 lines) is translated: structure,
  modules described by configuration, target record, routes, shared register, module registry, target navigation
  (principles, NAV rules, the entries of each workspace), shared record tabs, console, design (shell accessibility,
  messages, tokens, consistency, typography, emblem, principles, console, sign-in page, theme, responsive, shared
  table), session in the browser. The navigation labels are those of the interface (Steering, Practices, Projects,
  Compliance, Assistance, Settings; “My console”, “Follow-ups”, “To follow up”), the addresses those of batch 3
  (`?new=1`, `?tab=history`, `?status=Known+error`). The links to its headings follow.
- **Noted**: the interface calls both the workspace and its managers' section “Settings”; the page follows the
  interface. The date functions of `core/fields.js` keep their names ending in `Fr` and format in `en-GB`.
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6f.
