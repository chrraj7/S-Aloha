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
- **Remaining**: testing on iOS and Android; acting on problems and changes; attachments; offline
  mode; accessibility; publication in the stores.
- **Documentation**: `docs/action-plan.md` (status, pending actions, roadmap), `docs/reference/product.md`,
  `README.md`; the evening's continuation in a single documentation PR, at the maintainer's request
- **Commit**: The mobile application handles incidents
