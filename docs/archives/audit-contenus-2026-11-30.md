# Audit of the pages' content of 2026-11-30

<sub>[← Archives](readme.md)</sub>

Review of the interface page by page, made on the code of `main` (`b6e1459`) and on the screenshots
of `docs/screenshots`, on 2026-11-30. Only the **content** of the pages is judged: the navigation
was overhauled separately (navigation in spaces,
[#446](https://github.com/chrraj7/S-Aloha/pull/446)). Paths are relative to
`frontend/src/`, except those of `backend/`. The follow-ups are carried over to the
[action plan](../action-plan.md#content-of-the-pages-f15) (workstream F15).

**Severity.**
- **High**: blocks a task, accessibility barrier (level A), possible loss of
  input, legal deadline or security signal badly placed, or a featured capability
  invisible where it is useful.
- **Medium**: slows down noticeably, misleads, or behaves differently from elsewhere.
- **Low**: finish, text, consistency.

Each finding carries a unique number, reused by the action plan.

---

## Steering

### Console: `core/pages/Console.jsx`

1. **High. The assisted features are absent from the console.**
   - The Decisions group (`Console.jsx:179-189`) lists the staging area but not the
     Assisted CMDB proposals to decide (CMA-03).
   - Nor does it list the probable outages detected by triage (TRI-07);
     `ConsoleController.cs` returns neither.
   - *Why:* the console is “what requires your intervention”; a pending proposal or a
     probable outage are the very definition of it, and they are two of the three
     featured capabilities.
2. **High. The lists have no cap.**
   - “CIs to verify” returns *all* the CIs not verified for 12 months
     (`backend/Core/Pilotage/ConsoleController.cs:163-169`, without `Take`), and the counter of the
     Follow-ups tile adds them up.
   - Only “My declared problems” is bounded, at 10 (`ConsoleController.cs:55`).
   - *Why:* a year after an import of 500 CIs, the console shows 500 rows and drowns
     what is urgent.
3. **Medium. The Follow-ups are twelve flat lists, all amber** (`Console.jsx:191-230`).
   “My work” mixes six amber lists with its green lists (`Console.jsx:239-255`).
   *Why:* no hierarchy; the tone no longer means anything and the eye does not find the
   list that matters.
4. **Medium. The same incident can count twice.** `urgent` adds up
   `mySlaIncidents` and `slaIncidents` (`Console.jsx:105`). A manager who owns an
   incident at risk sees it in two lists, and the Urgent tile counts it twice.
5. **Medium. The empty console offers nothing.** “Everything is up to date” (`Console.jsx:152-160`)
   offers no next step: report an incident, make a request, search for an answer.
   *Why:* it is the home page of all users, and a user's is
   often empty.
6. **Low. Frozen date, NIS 2 texts.** Today's date is computed when the module loads
   (`Console.jsx:10`): a tab left open after midnight shows the day before. The labels
   “NIS 2 framework” and “NIS 2 assessments” (`Console.jsx:109, 201, 212`) are to be
   renamed with F12.

### Reporting: `core/pages/Reporting.jsx`, `core/pages/reporting/*`

The page is solid: filters in the URL, chart / data toggle, CSV and PDF export.

7. **Low. The indicators of the moment are not distinguished from those of the period.**
   “Major incidents in progress” and “Changes scheduled this week”
   (`reporting/Overview.jsx:32-38`) ignore the chosen period, whereas the filter bar
   (`Reporting.jsx:116-139`) suggests that everything follows the filter.
8. **Low. The title of the matrix is misleading.** “Priority impact matrix”
   (`reporting/Overview.jsx:48`) counts by priority; it is not an impact ×
   urgency matrix.
9. **Low. The printed report does not state the perimeter** (`Reporting.jsx:154`), whereas the
   CSV does (`Reporting.jsx:98-99`).
10. **Low. The measurement of the assisted features is only in Administration.** The share of
    suggestions accepted by triage (TRI-10) and by the Assisted CMDB (CMA-10) is absent from
    reporting: the managers who decide never see their quality.

---

## Registers

### Common register: `core/components/RecordList.jsx`

It serves Incidents, Requests, Changes, CIs, Services, Agreements, Knowledge,
Improvements, Projects, Assessments and Notifications.

11. **High. Rows do not open with the keyboard.**
    - `<tr className="clickable" onClick>` (`RecordList.jsx:112`) has neither a link nor a button: with the
      keyboard or a screen reader, impossible to open a record from eleven
      registers.
    - Same defect in `Problems.jsx:59`, `Staging.jsx:140` and `ChangeSchedule.jsx:86`.
    - The Inventory does it right, with a real link (`Inventory.jsx:27`).
    - WCAG criterion 2.1.1.
12. **High. There is no pagination.**
    - The API returns the whole register (`backend/Core/Records/RecordController.cs:232`); the
      page shows all the rows, without a total.
    - *Why:* a year of incidents makes thousands of rows. Only the audit log is
      paginated (`core/pages/admin/AuditLog.jsx:17-25`).
13. **Medium. The filters live in local state** (`RecordList.jsx:51-54`).
    - They are lost on returning from a record and cannot be shared.
    - They prevent the predefined filters (my incidents, SLA at risk…) that the panel of
      the navigation in spaces must show.
    - `Problems.jsx:18-21` shows the way: the filter read from the URL.
14. **Medium. Loading passes for an empty register.** The list starts empty
    (`RecordList.jsx:50`): while loading, the table shows “No incident
    recorded.” (`RecordList.jsx:119-120`).
15. **Medium. The search has neither a label nor a button.** The field has only a placeholder and
    searches only on the Enter key (`RecordList.jsx:78-79`), whereas the status lists
    reload at once (`RecordList.jsx:80-89`); these lists have no label either.
16. **Medium. Creation is a panel without an address.**
    - The form opens at the top of the register (`RecordList.jsx:24-41`).
    - “Save” stays greyed out without saying which field is missing (`RecordList.jsx:21-22, 40`).
17. **Low. The reference is split over two lines** (`RecordList.jsx:113`). Screenshot 26:
    “INC-2026- / 0041”, whereas it is the identifier people quote.

### Problems: `modules/problem-management/pages/Problems.jsx`

18. **Medium. The register is reimplemented separately** (`Problems.jsx:26-75`).
    - It has neither “Assigned to me” nor a manager column.
    - It has its own creation form (`Problems.jsx:77-120`), whose labels are not
      associated with the fields (`Problems.jsx:91-115`).
    - *Why:* two behaviours to learn and maintain; a fix to
      `RecordList` will not apply to it.
19. **Low. The “Actions” column is a bare number** (`Problems.jsx:66`), without saying how many
    are overdue.

### Corrective actions: `modules/problem-management/pages/Actions.jsx`

20. **Medium. An action's row leads nowhere** (`Actions.jsx:43`). Only the
    problem is a link: to update an action, one has to open the problem, then
    its Actions tab.
21. **Low. Being overdue is flagged only by colour and a “⚠”** (`Actions.jsx:46-48`),
    without the text “overdue”; the status filter has no label (`Actions.jsx:28`).

### Staging area: `modules/service-configuration-management/pages/Staging.jsx`

22. **High. One cannot decide in batches.**
    - Each asset is opened and decided one by one (`Staging.jsx:133-155`).
    - After a sweep of a large address range or an import from the directory, the queue
      counts hundreds of assets.
    - The Assisted CMDB queue, which the staging area feeds, can decide by selection; the staging area
      cannot (“Ignore the selection”, “Reconcile the 100 % matches”).
23. **Medium. The Assisted CMDB proposals are invisible in the list.** The candidate
    CI or the proposed type (CMA-08) appears only on the asset's record
    (`StagingAsset.jsx:162-187`), not in the “Reconciliation” column
    (`Staging.jsx:146-147`).
24. **Medium. The “To handle” view is filtered in the browser, after loading the whole
    staging area** (`Staging.jsx:89`): slow at scale, and there is no pagination.
25. **Low. The text cites a rule identifier**, “(CFG-40)” (`Staging.jsx:99`); see
    finding 94.

### Assisted CMDB: `modules/service-configuration-management/pages/AssistedCmdb.jsx`

26. **High. The queue of proposals, that is the work, comes last.** It is
    below the launch form and below the history of analyses
    (`AssistedCmdb.jsx:193-198`). Screenshot 28: the queue starts below the fold.
    *Why:* a manager who comes back to the page comes to decide, not to relaunch.
27. **Medium. Neither “select all” nor a filter by perimeter or by CI.** The table's header
    has no selection checkbox (`AssistedCmdb.jsx:133`); the only filter is on
    the task (`AssistedCmdb.jsx:121-126`).
28. **Medium. Batch decisions go out without progress or lock**
    (`AssistedCmdb.jsx:103-114`). The buttons stay active during processing: a double
    click decides twice, and one does not see “12 / 40”.
29. **Low. The manager sees neither their measurement nor a short text.** The measurement (CMA-10)
    is only in Administration, and the introduction is four lines long
    (`AssistedCmdb.jsx:188-191`).

### Inventory: `modules/service-configuration-management/pages/Inventory.jsx`

30. **Medium. “Incomplete governance” is flagged only by the colour of the row**
    (`warn-row`, `Inventory.jsx:25`). WCAG criterion 1.4.1.
31. **Low. The indicator tiles do not filter.** “End of support passed: 3”
    (`Inventory.jsx:114-124`) does not filter the list, whereas the filter exists
    (`Inventory.jsx:133-137`).

### Change schedule: `modules/change-enablement/pages/ChangeSchedule.jsx`

32. **Medium. This “schedule” has no calendar.** It is tables per week
    (`ChangeSchedule.jsx:78-102`), over a fixed window “from last week to the coming ones”
    (`ChangeSchedule.jsx:75`), without navigation in time.
33. **Medium. The freeze periods are in a separate card** (`ChangeSchedule.jsx:34-50,
    76`), not placed on the weeks. One does not see that a change falls in a freeze;
    only CI conflicts are marked (`ChangeSchedule.jsx:87-94`).

### Request catalogue: `modules/service-request-management/pages/RequestCatalog.jsx`

34. **Medium. The catalogue is a management table, even for the user**
    (`RequestCatalog.jsx:84-98`). No “Request” button on a model: the user
    goes through the register and a “Catalogue model” list
    (`service-request-management/config.jsx:48-50`). *Why:* in self-service, the
    catalogue is the entry point.
35. **Low. The management columns are shown to everyone** (`RequestCatalog.jsx:85, 93-94`):
    AD fulfilment group, “Disabled” status.

### Standard change models: `modules/change-enablement/pages/StandardChanges.jsx`

36. **Low. Nothing launches a change from a model.** The page says that a Standard
    change “is created from a model” (`StandardChanges.jsx:46`), but no
    “Create a change” action appears there (`StandardChanges.jsx:73-84`).
37. **Low. Suspended models can only be spotted in their row.** The “Review” button is
    in the actions column (`StandardChanges.jsx:82`), without a signal at the top of the page.

---

## Records

### Common record: `core/components/RecordDetail.jsx`

It serves all records, except those of a problem and of a staging area asset.

38. **High. Transitions go through a “Status” list and “Save”.**
    - `StatusField.jsx:15-22`, `RecordDetail.jsx:68-70, 77`: there is no button named
      after the step (“Take on”, “Resolve”, “Authorise”), though they are planned
      (`docs/reference/frontend.md:352`, 🔜).
    - The record's main action is hidden in a list, mixed with editing; the
      fields the transition requires (resolution, reason) are elsewhere in the form.
39. **High. An action of a panel erases the input in progress.**
    - Each action of a panel reloads the record: applying a suggestion, attaching,
      qualifying, saving the attributes.
    - The form is then recreated through its key (`RecordDetail.jsx:105, 137`): what
      was not saved disappears without warning.
    - Nothing warns either when changing tab or page.
40. **High. What is pressing comes after the form.** The panels are rendered below the
    entire edit form (`RecordDetail.jsx:136-139`): probable outage, suggestions,
    legal deadlines, Assisted CMDB proposals. See findings 49, 57 and 64.
41. **Medium. A record always opens on the edit form**
    (`RecordDetail.jsx:103, 107`), even when the page serves something else: reading an article,
    answering a questionnaire, following a project board. There is no reading view.
42. **Medium. A wall of rules is shown below the title.**
    - `config.help` shows 5 to 8 lines of rules on each record
      (`RecordDetail.jsx:128`; `incident-management/config.jsx:74`,
      `service-request-management/config.jsx:43`, `regulatory-notifications/config.jsx:70`;
      screenshot 10).
    - They are always visible, even for a regular user, and far from the field or the
      transition they explain.
43. **Low. The tabs do not say what they contain** (`RecordDetail.jsx:115-117`).
    Only a problem's record counts its actions; one does not know there are
    comments or attachments without opening the tab.

### Common tabs: `core/components/Attachments.jsx`, `LinkedItems.jsx`, `Comments.jsx`

44. **High. A file cannot be attached with the keyboard.**
    - `<input type="file" hidden>` inside a `<label class="btn">` (`Attachments.jsx:48-50`):
      the label does not take focus, and neither does the hidden field.
    - Same arrangement for the vendor import (`DiscoverySettings.jsx:459`).
    - WCAG criterion 2.1.1.
45. **Medium. Linking requires knowing the exact reference.** `LinkedItems.jsx:48-50`: neither
    search nor suggestion, field without a label. The “×” remove button has only “×”
    as its accessible name (`LinkedItems.jsx:41`, `Comments.jsx:38`).

### Common form: `core/components/RecordForm.jsx`, `StatusField.jsx`

46. **High. The labels are not associated with the fields.**
    - `<label>{fd.label}` has no `htmlFor` (`RecordForm.jsx:129`, `StatusField.jsx:16`):
      no creation or record field has an accessible name, and clicking the label does not
      give focus.
    - Same defect in `Problems.jsx:91-115`, `ProblemDetail.jsx:187-228` and
      `admin/Perimeters.jsx:33-35`.
    - WCAG criteria 1.3.1 and 4.1.2.
47. **Medium. The fields of all the steps are shown at once.** A New incident
    shows “Escalation reason”, “Resolution”, “Resolution code”, “Reason for waiting”
    and “Reopening reason” (`incident-management/config.jsx:35-48`, screenshot 10).
    `create: false` hides them only at creation; the `when` condition
    (`RecordForm.jsx:25`) exists but is not used here.
48. **Medium. The Admin can force a transition in a single click.** They see in the same list
    all the statuses “(forced transition)” (`StatusField.jsx:12, 20`), right next to the
    normal transitions.

### Incident record: `modules/incident-management/pages/IncidentDetail.jsx`

49. **High. “Probable outage” and the triage suggestions are below the form**
    (`IncidentDetail.jsx:200-204`). The banner (TRI-07) and its two decisions (attach,
    declare major) come after some fifteen fields; screenshot 10: the form
    fills the screen. *Why:* it is the most urgent information on the record, and a
    featured capability.
50. **Medium. Seven blocks pile up in “Information”** (`IncidentDetail.jsx:200-204`):
    form, probable outage, suggestions, regulatory notifications, same outage, underlying
    cause, similar cases, without hierarchy.
51. **Medium. While typing, triage arrives far from the fields it fills.**
    - The suggestions are shown below the whole form (`RecordList.jsx:35-39`,
      `TriageSuggestions.jsx:43`), without an announcement to screen readers (`aria-live`).
    - “Nearby open incidents” does not offer “Attach to…” (`TriageSuggestions.jsx:53-58`).
      Screenshot 26: four open VPN incidents, and the user creates a fifth.
52. **Low. Qualification refers to the form instead of acting.** It invites to tick
    “the Major incident checkbox” of the form (`IncidentDetail.jsx:144`) instead of offering
    the action.

### Problem record: `modules/problem-management/pages/ProblemDetail.jsx`

53. **Medium. The record is reimplemented outside `RecordDetail`**
    (`ProblemDetail.jsx:110-158`, Information tab `ProblemDetail.jsx:160-246`). There is
    no “Attachments” tab (`ProblemDetail.jsx:143-144`), unlike the common
    tabs. Fixes to the common record will not apply to it.
54. **Low. The non-manager sees the whole form disabled**, with a sentence at the
    bottom (`ProblemDetail.jsx:236-238`), rather than a reading view.

### CI record: `modules/service-configuration-management/pages/ConfigurationItemDetail.jsx`

55. **Medium. Two forms and two “Save” buttons on the same tab.** The common form
    is followed by “Attributes” (`ConfigurationItemDetail.jsx:120-145`), whose
    saving reloads the record and erases the input of the first (finding 39).
56. **Low. The information is arranged according to two logics.** “Relations and impact” is
    a tab, but “Verification” (CFG-15) and “Discovery” are cards below the
    form (`ConfigurationItemDetail.jsx:161, 185`).
57. **Medium. The Assisted CMDB proposals are below the form**
    (`ConfigurationItemDetail.jsx:206`), where the manager does not see them on opening the
    record.

### Project record: `modules/project-management/pages/ProjectDetail.jsx`

The board is good: drag and drop, with a status list on each card as a
keyboard alternative (screenshot 17).

58. **Low. The record opens on “Information”**, whereas the team comes for the
    board or the backlog (finding 41).
59. **Low. The header is a single sentence.** “Created by… · Scrum · Validated by… on… ·
    Budget 60,000” wraps in the middle of a date (screenshot 17).

### Assessment record: `modules/compliance-assessment/pages/AssessmentDetail.jsx`

With `components/Questionnaire.jsx` and `components/Synthesis.jsx`.

60. **Medium. The work and the result are hidden behind the metadata.** The record
    opens on the form; the questionnaire is the 2nd tab and the summary the 3rd
    (`AssessmentDetail.jsx:10-14`).
61. **Medium. The questionnaire does not help to finish.** Only one objective opens at a time
    (`Questionnaire.jsx:124`), without an “unanswered” filter or a “next unanswered”.
    Screenshot 18: 91 requirements answered out of 152.
62. **Low. A pillar without an answer looks as if it had a value.** It is shown with a
    bar stub and “—” (screenshot 18: Defence, Resilience). The label “NIS 2
    compliance” of the back link is to be renamed with F12.

### Notification record: `modules/regulatory-notifications/pages/DeclarationDetail.jsx`

63. **Medium. The sections message refers to a tab that does not exist.** It cites
    “the Details tab” (`DeclarationDetail.jsx:50`), whereas the tabs are
    Information, Links, Comments…
64. **High. The legal deadlines come after the whole form**
    (`DeclarationDetail.jsx:56`, `RecordDetail.jsx:136-138`). The 24 h warning, the
    72 h notification and the final report are the last thing on the page.
65. **Medium. No remaining time is shown.** One sees only dates
    (`DeclarationDetail.jsx:22`), and the overdue badge arrives only once the deadline has passed
    (`DeclarationDetail.jsx:24`). For a 24 h deadline, the useful information is “5 h left”.
66. **Medium. Recording a submission means entering a date in the form**
    (`regulatory-notifications/config.jsx:55-58`). There is no “Early warning
    sent” action; the content freezes at submission (DRG-07) without the page saying so.

### Record of a staging area asset: `modules/service-configuration-management/pages/StagingAsset.jsx`

The Assisted CMDB is well placed there, in the decision block.

67. **Medium. There is no “next asset”.** After a decision, one goes back to the list
    (`StagingAsset.jsx:225, 241`): on a queue of hundreds of assets, each decision costs
    three clicks and a reload.
68. **Low. The decision precedes the evidence.** “Your decision” (`StagingAsset.jsx:261`)
    comes before “What discovery saw” and “Reconciliation”
    (`StagingAsset.jsx:262-265`).
69. **Low. The confirmations are the browser's.** `window.confirm`
    (`StagingAsset.jsx:195, 219, 240`), whereas the application has its own dialog;
    see finding 92.

### Article record: `modules/knowledge-management/pages/ArticleDetail.jsx`

70. **Medium. An article opens on its Markdown source, not on “Reading”**
    (`ArticleDetail.jsx:119`, `RecordDetail.jsx:103`), whereas most people come to read it.
71. **Low. The article's life cycle and its versions are below the form**
    (`ArticleDetail.jsx:120`).

---

## Settings

### Preferences and access tokens: `core/pages/Preferences.jsx`, `core/pages/AccessTokens.jsx`

72. **High. The MCP server has no instructions.**
    - The page gives only the address (`AccessTokens.jsx:36-37`): no example of
      configuring a client (`Authorization: Bearer …` header), no trial, nothing about what
      the assistant will be able to read.
    - *Why:* it is one of the three featured capabilities, and the user does not
      know how to go from the token to its use.
73. **Medium. “Copy” confirms nothing** (`AccessTokens.jsx:31, 37, 41`).
    - No “Copied”.
    - Without a clipboard (address over `http`), nothing happens, without a word.
    - It is risky for a token that is shown only once.
74. **Low. Errors badly announced, page badly presented.**
    - Errors are announced as `role="status"` (`AccessTokens.jsx:38`).
    - “My preferences” speaks only of emails (`Preferences.jsx:21-22`), then adds
      the tokens without an introduction (`Preferences.jsx:41`).

### Configuration

Categories, Naming convention, Network discovery, NIS 2 framework.

75. **Medium. A change of SSH key or certificate appears only in the 4th tab of
    discovery** (`DiscoverySettings.jsx:398-411`), neither in the console nor in a notification.
    *Why:* it is a security signal (possible interception), not a setting.
76. **Low. The naming convention has eight “Save” buttons.** Eight cards each have
    their own (`AssistedCmdb.jsx:229-244`); one does not know what remains to be saved.
77. **Low. “NIS 2 framework” is to be renamed with F12** (`ReferentialSettings.jsx:34`):
    the page will become “Frameworks”, with the NIS 2 and Imported tabs.

### Optional features: `core/pages/admin/OptionalFeatures.jsx`

78. **High. The Assisted CMDB's prerequisite is set at the bottom of the page.** The language
    model (OPT-03) comes after the three cards (`OptionalFeatures.jsx:80-82`). The Admin
    clicks “Enable”, is refused, and has to look for the card further down.
79. **Medium. A never-ending page.** Each card carries all its settings and its measurement
    (`OptionalFeatures.jsx:59-63`), without a summary of the three states at the top or anchors.
80. **Low. Enabling or switching off goes through a browser confirmation**
    (`OptionalFeatures.jsx:26`).

### Other administration pages

Users, Perimeters, Index, Mail and storage, Health, Audit log, Duplicates.

81. **Low. Operations jargon in the introductions.** “Merged by rank”
    (`SearchIndexAdmin.jsx:23`), “key `Discovery:VaultKey`”
    (`admin/PlatformSettings.jsx:119`).
82. **Low. The state of the containers is read in two places without a link.** “Health” and
    “Optional features” each give it (`OptionalFeatures.jsx:39-41`), without
    a cross-reference from one to the other.

---

## Sign-in: `core/pages/Login.jsx`

83. **Medium. The requested page is lost.** After signing in, one always lands on the
    console (`Login.jsx:35`, `App.jsx:65`: `Navigate` without state). A notification link
    or a shared record leads to the console.
84. **Medium. A sign-in failure is not announced**: the error has no `role="alert"`
    (`Login.jsx:92`).
85. **Low. The label is not aligned with decision D4.** “ITIL platform of the IT department”
    and “ITIL platform” (`Login.jsx:53, 85`) must become “IT service management”.
86. **Low. The page promises the three assisted features even when switched off**
    (`Login.jsx:11-20`). It is defensible on a presentation page, provided it is
    assumed.

---

## Cross-cutting findings

87. **Low. Statuses are not shown the same way everywhere.**
    - Register badges through `StatusBadge`, but a class cobbled together from the label
      (`Console.jsx:8`, `Problems.jsx:62`).
    - Status as plain text (`Actions.jsx:45`, `RequestCatalog.jsx:94`).
    - The same status changes appearance from one page to another.
88. **Medium. Feedback messages follow no rule.**
    - A success is shown in a recoloured `.error` block (`RecordDetail.jsx:63`,
      `admin/PerimeterDetail.jsx:41`).
    - Some errors are `role="status"` (`admin/PlatformSettings.jsx:17`,
      `AccessTokens.jsx:38`).
    - Many errors have no role (`Console.jsx:84`, `RecordList.jsx:74`,
      `Problems.jsx:36`, `Login.jsx:92`).
89. **Medium. Loading does not look like loading.** It is “Loading…” as plain
    text, or nothing at all (finding 14): no skeleton, and
    pages that jump when the data arrive.
90. **Low. The tabs do not have complete ARIA.**
    - `role="tab"` without `aria-controls` or `tabpanel`, and without arrow keys:
      `RecordDetail.jsx:130-134`, `Reporting.jsx:141-151`, `Inventory.jsx:127-129`,
      `ProblemDetail.jsx:142-147`.
91. **Low. Inline styles bypass the tokens.** Thirty-four inline styles use
    `var(--navy)` (historical alias, `frontend.md:400-402`), for example
    `RecordList.jsx:25`, `ChangeSchedule.jsx:34, 80` and `LinkedItems.jsx:26`.
92. **Low. Thirteen `window.confirm` confirmations** in seven files (discovery, staging area,
    comments, tokens, perimeters, features, projects), whereas `DeleteDialog`
    exists.
93. **Low. Dates are formatted in three ways**, `dateFr`, `toLocaleDateString` and
    `dateTimeFr` (`ProblemDetail.jsx:133-134`, `Actions.jsx:47`).
94. **Low. Rule identifiers appear in the displayed texts.**
    “(CFG-40)” (`Staging.jsx:99`), “(SOC-22)” (`admin/PlatformSettings.jsx:38`),
    “(OPT-25)” (`admin/AssistedCmdbSettings.jsx:92`), “(DRG-05)”, “(DRG-07)”,
    “(DRG-10)” (`regulatory-notifications/config.jsx:35-55`), “(CFG-43)”
    (`service-configuration-management/config.jsx:48`). These are internal references
    without meaning for the user.

---

## Summary by severity

| Severity | Count | Findings |
|---|---|---|
| **High** | 15 | 1, 2, 11, 12, 22, 26, 38, 39, 40, 44, 46, 49, 64, 72, 78 |
| **Medium** | 41 | 3, 4, 5, 13, 14, 15, 16, 18, 20, 23, 24, 27, 28, 30, 32, 33, 34, 41, 42, 45, 47, 48, 50, 51, 53, 55, 57, 60, 61, 63, 65, 66, 67, 70, 73, 75, 79, 83, 84, 88, 89 |
| **Low** | 38 | 6, 7, 8, 9, 10, 17, 19, 21, 25, 29, 31, 35, 36, 37, 43, 52, 54, 56, 58, 59, 62, 68, 69, 71, 74, 76, 77, 80, 81, 82, 85, 86, 87, 90, 91, 92, 93, 94 |

### By page

| Group | Page | High | Medium | Low | Total |
|---|---|---|---|---|---|
| Steering | Console | 2 | 3 | 1 | 6 |
| Steering | Reporting | 0 | 0 | 4 | 4 |
| Registers | Common register | 2 | 4 | 1 | 7 |
| Registers | Problems | 0 | 1 | 1 | 2 |
| Registers | Corrective actions | 0 | 1 | 1 | 2 |
| Registers | Staging area | 1 | 2 | 1 | 4 |
| Registers | Assisted CMDB | 1 | 2 | 1 | 4 |
| Registers | Inventory | 0 | 1 | 1 | 2 |
| Registers | Change schedule | 0 | 2 | 0 | 2 |
| Registers | Request catalogue | 0 | 1 | 1 | 2 |
| Registers | Standard change models | 0 | 0 | 2 | 2 |
| Records | Common record | 3 | 2 | 1 | 6 |
| Records | Common tabs | 1 | 1 | 0 | 2 |
| Records | Common form | 1 | 2 | 0 | 3 |
| Records | Incident record | 1 | 2 | 1 | 4 |
| Records | Problem record | 0 | 1 | 1 | 2 |
| Records | CI record | 0 | 2 | 1 | 3 |
| Records | Project record | 0 | 0 | 2 | 2 |
| Records | Assessment record | 0 | 2 | 1 | 3 |
| Records | Notification record | 1 | 3 | 0 | 4 |
| Records | Record of a staging area asset | 0 | 1 | 2 | 3 |
| Records | Article record | 0 | 1 | 1 | 2 |
| Settings | Preferences and access tokens | 1 | 1 | 1 | 3 |
| Settings | Configuration | 0 | 1 | 2 | 3 |
| Settings | Optional features | 1 | 1 | 1 | 3 |
| Settings | Other administration pages | 0 | 0 | 2 | 2 |
| Sign-in | Sign-in | 0 | 2 | 2 | 4 |
| — | Cross-cutting | 0 | 2 | 6 | 8 |
| | **Total** | **15** | **41** | **38** | **94** |

**Reading.** The 15 severe findings concentrate on four areas, which affect almost
every page:
- the **common record and its form**: 38, 39, 40, 44, 46, five findings that apply to
  all records;
- the **common register**: 11, 12, for eleven registers;
- the **console**: 1, 2;
- the **decision queues**: staging area (22) and Assisted CMDB (26).

Then come four severe findings specific to a page: the **incident record** (probable
outage below the form, 49), the **notification record** (legal deadlines at the bottom, 64), the
**MCP server** (no instructions, 72) and the **optional features** (prerequisite
at the bottom of the page, 78).

Workstream F15 of the action plan handles these pages first, protected input at the top.
