# 2026-12-12 — The mobile application handles incidents

<sub>[← Archives](../readme.md)</sub>

- **What**: [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) reaches the "Mobile MVP" milestone of its
  roadmap, apart from device testing (S-Aloha Mobile#16 and #17). The home screen becomes the incident
  register: search by reference or title, views (all, mine, major, SLA at risk), status filter, applied by the
  API, one page of 20 at a time. The record shows the state and the SLA, the assignment, the
  classification, the times, the resolution and the comments, and offers what the API's status graph
  allows: take ownership, start, put on hold with its reason, resume, resolve with the resolution and its
  code, reopen with a reason, close; adding a comment, public or work note.
  As the API has no partial update, the record is reread just before writing and all the other
  fields are sent back as they were. Times are displayed in the organisation's time zone, followed by the
  offset when the device is elsewhere (ORG-11, ORG-13).
- **Defects fixed along the way** in the client: calls without a timeout, a non-JSON response reported
  as a syntax error, 403 and 404 errors without a readable message, the whole register downloaded for twenty
  rows, a sign-in screen that could not scroll, sign-in sent with an empty identifier.
- **Verified**: mobile repository checks green (types, 35 unit tests, dependencies, export); client
  run by Node.js against the `main` demonstration stack and, for reading, against the published
  v1.1.1 images, with the three demonstration accounts; an update without changes to each open
  incident only moves the update date; screens walked through in a headless browser at
  390 × 844. The screens were not launched on a device.
- **Continued, the same day** (S-Aloha Mobile#18 and #19): reporting an incident (title, description, impact,
  urgency, security flag, and the services, categories, channel and perimeter offered by the organisation);
  assignment to a person or a group found in the directory, moving to another group requiring its
  reason (INC-17); editing the fields of an open incident, where only the changed fields are written to
  the record reread just before. Tested on the laboratory (`main` of 2026-12-09) through the client and the
  screens, with test incidents deleted afterwards.
- **Continued, in the afternoon and evening** (S-Aloha Mobile#20 to #33): service requests, problems and changes
  (register with search, "mine", status and sorting; record and comments); handling a request
  (approve, reject with its reason, take, fulfil, dispute, confirm, cancel), its tasks and its
  satisfaction survey, its submission from the catalogue, for oneself or for a person in the directory;
  affected user of an incident; counters at the top of the home screen, each opening its filtered list;
  history of a record (audit log); account screen, with the role on each perimeter;
  links of a record (parent and child incidents, records linked in both directions), linking and
  unlinking by reference, attaching an open incident to a parent or detaching it (INC-16); major incident
  declared or withdrawn by a manager, at reporting or afterwards, with what it implies (INC-13,
  INC-15); editing a resolved incident, or a closed one by a manager (SOC-15); removing one's own
  comment; cumulative views of the incident register, filter by person or by team, sorting by
  priority, status or due date depending on the register. Sorting (`sort`) does not exist in v1.1.1: the
  application checks the order of the page received and says that the register stays from newest to oldest
  rather than displaying an order it does not have.
- **Decision** (maintainer, in the evening): **no API changes for mobile**. The client sticks to the
  existing routes; what would require a change (push notifications, which assume registering the
  device with the server; filters by priority, category or period; sorting incidents by due date;
  token renewal) is not planned.
- **Verified** (#20 to #33): mobile repository checks green on every PR (types, 102 unit tests at the end of
  the day, dependencies, export); #20 to #25 tested on the laboratory (`main` of 2026-12-09) through the client and
  the screens, test data deleted afterwards; #26 to #33 walked through in a headless browser,
  from the web export, against a simulated API reproducing the shapes, rules and messages read in the code
  of S-Aloha, and for sorting against an API that ignores it like v1.1.1. No screen launched on a device.
- **Continued, at night** (S-Aloha Mobile#34 to #47): the mobile roadmap is aligned with the decision (section
  "Out of Scope": what would require a new or changed route); notifications that S-Aloha keeps for the
  user, with the unread counter on the home screen, instead of push notifications; warning in the last
  30 minutes of the session, the expiry read from the token itself; knowledge articles, configuration
  items and services read-only, also opened from a link; search by reference or by words; requalifying a
  request as an incident or a change (REQ-12) and a task assigned to a person or a team; a manager moves a
  problem forward (analysis, known error and workaround, resolution with the root cause, closure with its code,
  reopening); a change is assessed with its plans, authorised or rejected, scheduled with times entered in the
  organisation's time zone (ORG-13), implemented and closed with its result and, if needed, its post-implementation
  review; similar cases to link; indicators of the last 30 days (health, key figures, volume, open work by
  priority) and counters of problems to qualify and changes to authorise; taking ownership from the register;
  screen covered as soon as the application leaves the foreground; connection test; choice of the S-Aloha
  server, kept in secure storage.
- **Verified** (#34 to #47): mobile repository checks green on every PR (136 unit tests at the end of the night); each
  screen walked through in a headless browser, from the web export, against simulated APIs derived from the code of
  S-Aloha, refusals included. Neither laboratory nor device.
- **Then** (S-Aloha Mobile#48 to #50): filters and order of each register kept from one session to the next, tied
  to the server; tablets and landscape (centred reading width, up to five counters per row, device orientation
  followed); light and dark themes, according to the system's appearance at launch or the choice made on the account
  screen, the new light theme keeping a contrast of at least 4.5:1 (WCAG AA) checked by the tests. Checks green
  (144 unit tests), screens walked through in a headless browser; neither laboratory nor device.
- **Finally** (S-Aloha Mobile#51 and #52): pinned and recently viewed records, on a screen of their own, kept on the
  device per server and under the 2,048 bytes that some Android versions accept per value; data reread on returning
  to the foreground after 30 seconds away (call, other application, locked screen), and time of the last update on
  the registers. Checks green (149 unit tests), screens walked through in a headless browser; neither laboratory nor
  device.
- **And then** (S-Aloha Mobile#53 and #54): "My work", the lists of the web console (what is assigned to the user or
  expected from them; steering for a manager), five rows and the total of each; search for people and teams in the
  directory, and going from a name (or from the owner of an incident) to their incidents. Checks green (152 unit
  tests), screens walked through in a headless browser; neither laboratory nor device.
- **Remaining**: testing on iOS and Android; what requires a native module (attachments, offline mode, local alerts,
  biometrics, screenshot blocking, self-signed certificates); accessibility proven with a screen reader; theme change
  without restarting; publication in the stores.
- **Documentation**: `docs/action-plan.md` (status, pending actions, roadmap), `docs/reference/product.md`,
  `README.md`; the evening's continuation in a single documentation PR, at the maintainer's request, then the night's
  (#34 to #47) in a second, #48 to #50 in a third, #51 and #52 in a fourth, #53 and #54 in a fifth
- **Commit**: The mobile application handles incidents
