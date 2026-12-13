# ADR-0027 — Navigation in workspaces: a workspace rail and a contextual panel, a "Go to" palette

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-30
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The sidebar stacked six sections (Steering, Practices, Projects, Compliance &
regulation, Configuration, Administration) in a single 248 px list. An audit of
the bar (2026-11-30) measured:

- **25 top-level entries for an Admin**, about 1,180 px of list for about
  690 px visible at 1440 × 900: Administration fell below the fold, and the style that
  was meant to anchor Configuration and Administration at the bottom (`margin-top: auto`) only held
  if the list was shorter than the screen;
- **the three highlighted features were the least visible in the menu**: no
  entry for assisted triage, the assisted CMDB as the fourth sub-entry of Configuration,
  visible only with Configuration open, the MCP server reduced to an icon without a label
  at the bottom;
- "My preferences" was never marked active; Configuration carried the blue marker of the
  practices; the section titles only reached a contrast of 3.9:1;
- the CMDB's "Configuration" and the managers' "Configuration" section sat side by side, "Improvement (CSI)" was the only
  English acronym, "NIS 2" named a framework while the register would host the
  imported frameworks (ADR-0025);
- nothing helped to go fast: no global search, no quick creation, no counter on
  the work queues (staging area, assisted CMDB suggestions).

## Decision

1. **A 64 px workspace rail, always visible**: Steering, Practices, Projects,
   Compliance, **Assistance** (as soon as an assisted feature is switched on) and, at the bottom,
   Settings, the bell and the account menu. A workspace appears only if it has an entry
   visible for the role (NAV-01).
2. **A 216 px panel shows the tree of the workspace displayed**, sub-entries always
   visible. The workspace displayed is that of the open page, or the one chosen in the rail
   as long as it contains the open page; the panel folds (rail only, choice remembered),
   and the rail then shows a workspace's entries in a flyout menu (NAV-02).
3. **Settings** brings together My account (preferences, access tokens), Configuration and
   Administration in sub-groups (access, platform, traceability and data): "doing" and
   "setting" no longer sit side by side.
4. **Assistance** brings together the shortcuts of assisted triage, the assisted CMDB and the MCP
   server to pages that exist elsewhere; it is never the home workspace of a
   page, and only one panel is displayed at a time: the active state stays unique (NAV-07).
5. **A "Go to" palette (Ctrl K)** finds a menu page, a recent record, an allowed
   creation, and opens a record by its reference (NAV-03); **"+ New"** opens
   the register's form through its address, `?new=1` (NAV-05).
6. **Queue counters** (staging area, assisted CMDB suggestions) through a light API
   endpoint, re-read at most once a minute (NAV-04); **pinned and recent items** kept
   in the browser (NAV-06).
7. **Labels**: "IT service management" instead of "ITIL platform", "Continual
   improvement", "Assessments" (formerly "NIS 2"), "Compliance"; "Configuration" (the CMDB) and
   the managers' configuration section, now "Settings", are kept.
8. The registry `frontend/src/modules/registry.js` remains the **single source**: Steering
   enters it, with the workspaces, Assistance and the creations.

## Consequences

- One workspace at a time: moving from the practices to compliance costs one click on the rail. In
  return, the list no longer exceeds the screen, for any role.
- The open bar is 280 px instead of 248; the rail alone, 64 px as before.
- Two new routes: `GET /api/console/counters` and `GET /api/links/resolve`.
- Pinned and recent items do not follow the user from one workstation to another: they live in the
  browser, like the menu's folding (comfort, not data).
- The shell's tests are rewritten and `docs/reference/frontend.md` (Target navigation,
  Design) redone in the same PR. The screenshots in `docs/screenshots` still show
  the old bar: they will be redone after the review of the pages' content, which will
  change them too.
- F12 and F13 find their place without a new entry: Assessments (shared register),
  Settings › Configuration › Frameworks, the "Inventory agents" tab of Network discovery.

## Alternatives considered

- **Reordering the six sections** (reserved sections folded by default,
  Administration in sub-groups): the length is only hidden, with Administration unfolded the
  bar is 1.7 screens again, and the highlighting stays discreet. Set aside.
- **Two workspaces, work and settings** (the bar carries only the work, a
  "Settings" entry opens a settings menu): less costly, but without counters, pinned or
  recent items, and the three assisted features only gain a badge from it. Set aside in
  favour of the workspace rail, which keeps its principle (the Settings workspace).
- **An "Assisted features" section in the list**: a strong showcase, but it
  duplicates entries in the same list and makes the active state ambiguous. Replaced by the
  Assistance workspace, displayed on its own.
- **Pinned and recent items on the server side**: they would follow the user, at the cost of a table,
  an API and a migration. Set aside for this version.
