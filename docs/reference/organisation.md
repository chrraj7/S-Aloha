# 🏢 Organisation

> Identity and time of the organisation that uses S-Aloha, set by the Admin
> (Administration › Organisation). The organisation's name and logo come first,
> S-Aloha stays named; every time is read and computed in the organisation's
> time zone. Rule prefix: **ORG**. Decision:
> [ADR-0029](../decisions/adr-0029-organisation-identity-and-time.md).

<sub>[← Documentation](../readme.md) · [Administration](administration.md) · [Business rules](business-rules.md) · [Frontend](frontend.md) · [Operations](operations.md)</sub>

## 1. Purpose

That everyone recognises their organisation's tool, and that “today”, “overdue” or
“09:12” mean the same thing for everyone, in Paris as in Mahajanga or Papeete.

## 2. Rules

### Identity

| ID | Rule | Status | Batch |
|---|---|---|---|
| ORG-01 | **Single setting** (Admin): Administration › Organisation, a single row in the database; each modification is traced in the audit log (type `setting`, reference “Organisation”, field, before and after; for a logo: “replaced” or “removed”, never its content) | ✅ (`OrganisationSettings` table and logos apart, `OrganisationLogos`; log: one field per modification, “replaced” or “removed” for a logo; “Organisation” filter of the audit log) | 3 |
| ORG-02 | **Without settings, nothing changes**: without a name, the interface shows “S-Aloha” and “IT service management”; without a logo, the S-Aloha emblem | ✅ (without settings: header, sign-in, tab, emails and error pages as before) | 3 |
| ORG-03 | **Name** (100 characters) and **short name** (20, the name by default). They appear in the header of the navigation panel (name and logo), the tab title (“<short name> · S-Aloha”, preceded by the title of the open page: “Incidents · <short name> · S-Aloha”), the sign-in page, the subject of the emails (“<short name>: 3 new notifications”) and the error pages | ✅ (panel, drawer and mobile bar; tab; sign-in card; subject of the emails, test included; the short name falls back on the name) | 3 |
| ORG-04 | **Co-branding**: S-Aloha stays named (under the organisation's name in the panel, “with S-Aloha” on the sign-in page); the “Source code · AGPLv3” link stays on the sign-in page and at the foot of the navigation, without a setting to remove it ([ADR-0006](../decisions/adr-0006-agplv3-licence.md)) | ✅ (“S-Aloha” under the name in the panel, “with S-Aloha” on the sign-in card; the “Source code · AGPLv3” link stays, no field removes it) | 3 |
| ORG-05 | **Logo**: one version for the light theme, one for the dark theme (optional: otherwise, the light one); PNG or WebP, 512 KB at most, 32 to 2,048 pixels per side; type recognised from the file's signature, not from its name; SVG and any other format refused (400). Kept in the database, served by the API with a fixed type and `X-Content-Type-Options: nosniff` | ✅ (`LogoImage`: PNG or WebP signature — VP8, VP8L, VP8X —, dimensions read from the header, without a library; fixed type, `nosniff`, long cache with the hash; panel on a dark background: dark version, otherwise the light one; sign-in card: that of the theme) | 3 |
| ORG-06 | **Sign-in page**: a message (300 characters, plain text) and the **support contact** (email, phone, http(s) link), repeated on the error pages and at the foot of the emails | ✅ (message in plain text; email, phone and http(s) link checked; repeated on the sign-in card, the error pages and at the foot of the emails) | 3 |
| ORG-07 | **Public read**: `GET /api/organisation`, without signing in, only returns the name, the short name, the presence and version of the logos, the message, the contact and the time zone | ✅ (`timeZone`, `name`, `shortName`, `loginMessage`, `support`, `logos`; nothing else, checked by the tests) | 3 |

### Time

| ID | Rule | Status | Batch |
|---|---|---|---|
| ORG-10 | **Organisation's time zone**: an IANA name known to the system (400 otherwise). At upgrade: `Discovery:TimeZone` if it is set, otherwise `Europe/Paris`. A time zone that can no longer be found puts the Health page in “Degraded” with the reason; never a silent fallback to UTC | ✅ (setting, initial value at startup if the row is missing, IANA name required: a Windows name is refused; Health: “Organisation time”; the API image carries tzdata, checked on 2026-12-07) | 3 |
| ORG-11 | **Instants and calendar dates**: an instant (creation, resolution, audit log) is stored in UTC; a **calendar date** (deadline, review date, public holiday, validity dates) has no time zone: it is shown as entered, never converted | ✅ (API: compared with the organisation's current date, without conversion; interface: shown and entered as they are, `calendarFr` of `core/fields.js`; the deadline of a request entered as a day runs until midnight, organisation time, a deadline computed from the template's time remains an instant) | 3 |
| ORG-12 | **Today**: on the server side, the current date, the day after a deadline (overdue, [PRB-19](practices/problem-management.md)), the day, week and month bounds of the console and reporting, the year of the references ([SOC-01](business-rules.md)) and the default review date ([KB-11](practices/knowledge-management.md)) are computed in the organisation's time zone | ✅ (`OrganisationClock`: console, reporting, overdue items, request deadlines compared with the organisation's midnight, audit log bounds, grouping by month, year of the references, default review) | 3 |
| ORG-13 | **Display**: every time is shown in the organisation's time zone, for every user; when the workstation's time zone differs, the offset follows the time (“09:12 UTC+1”). CSV exports ([SOC-19](business-rules.md)) give the times in this time zone and name it in the column header | ✅ (`core/fields.js`, time zone read without signing in when the application loads; offset shown when the workstation's differs at that instant; CSV exports of reporting and of the audit log, header “Start (Europe/Paris)”) | 3 |
| ORG-14 | **Entry**: a “date and time” field (forms, freeze periods, awareness of an incident) is read in the organisation's time zone, whatever the workstation, and says so next to the field | ✅ (forms, freeze periods, awareness of an incident, submission of a notification: “time in Paris” under the field; an hour skipped at the change to summer time moves one hour later) | 3 |
| ORG-15 | **Services**: a service without a time zone ([SLM-14](practices/service-level-management.md)) counts its SLAs in the organisation's time zone, and no longer in UTC | ✅ (SLA deadlines are computed at creation: an earlier incident keeps its own) | 3 |
| ORG-16 | **Default working calendar** (days, time slot, public holidays): it prefills a new service, without effect on the existing services | ✅ (`GET /api/organisation/calendar`; prefills the form of a new service without replacing an entry; set in Administration › Organisation, Time card) | 3 |
| ORG-17 | **Discovery**: the scan windows ([CFG-46](practices/service-configuration-management.md)) follow the organisation's time zone; `Discovery:TimeZone` only serves for the initial value (ORG-10) | ✅ (time zone reread at each run of the scheduler) | 3 |
| ORG-18 | **Daily digest** ([SOC-22](business-rules.md#8-notifications)): sent once a day at the set time (07:30 by default), in the organisation's time zone, with the notifications received since the previous one | ✅ (at the first check after the set time, 07:30 by default) | 3 |

## 3. Interface

| Place | Content | Status |
|---|---|---|
| Administration › Organisation (Admin) | Two cards, Identity and Time; next to the identity, a **preview** of the panel's header and of the sign-in page, in both themes; upload and removal of the logos; time zone chosen from a list with search, the organisation's current time shown | ✅ (Identity card: name, short name, message, contact, light and dark logos, preview of the panel and the sign-in card in light and dark; Time card) |
| Navigation panel | At the top: the organisation's logo and name, “S-Aloha” below; without settings, the current header | ✅ |
| Sign-in page | The organisation's logo and name, “with S-Aloha”, message, support contact; the brand panel and the four blocks stay | ✅ |
| “Date and time” fields | The time zone next to the field (“time in Paris”) | ✅ |

![Administration › Organisation, without settings, like the demo stack](../screenshots/30-administration-organisation.png)

## 4. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/organisation` | None | Public read (ORG-07): `timeZone`, `name`, `shortName` (otherwise, the name), `loginMessage`, `support` (`email`, `phone`, `url`), `logos` (`light`, `dark`: hash or null) |
| `GET /api/organisation/calendar` | User | Default working calendar and time zone, for the form of a new service (ORG-16) |
| `GET /api/organisation/logo?theme=light\|dark` | None | The logo (ORG-05), cached with its hash; 404 without a logo |
| `GET/PUT /api/admin/settings/organisation` | Admin | Identity and time (ORG-01 to ORG-18): `name`, `shortName`, `loginMessage`, `supportEmail`, `supportPhone`, `supportUrl`, `timeZone`, `defaultWorkingDays`, `defaultOpeningTime`, `defaultClosingTime`, `defaultHolidays`, `digestTime`; **an absent field stays unchanged** (each card is saved on its own), an empty value clears an optional field; the read also returns `support`, `logos`, `localNow` (the organisation's time) and `problem` (time zone not found); 400: name, short name or message too long, control character in a name, invalid support email, phone or link, unknown or non-IANA time zone, invalid calendar (SLM-14 rules), digest time outside `HH:mm` |
| `PUT/DELETE /api/admin/settings/organisation/logo?theme=light\|dark` | Admin | Upload (`file` field of a form) and removal of a logo (ORG-05); return `{ light, dark }`; 400: unknown theme, missing file, too heavy, unrecognised format or dimensions out of bounds |

## 5. Outside this version

- **Regulatory identity**: company name, legal identifier, default NIS 2 category
  ([NIS-01](practices/nis2-compliance.md)), CISO and DPO contacts for the
  [notifications](practices/regulatory-notifications.md).
- Time zone preference per user; time zone per perimeter.
- Organisation colours: the visual language stays S-Aloha's
  ([ADR-0021](../decisions/adr-0021-visual-language-v2-dark-and-new-emblem.md)).

## 6. Acceptance scenarios

- **ORG-02** — *Given* an installation upgraded without settings, *when* the sign-in page is opened, *then* it is identical to that of the previous version.
- **ORG-04** — *Given* a name and a logo set, *when* the sign-in page is opened, *then* the “Source code · AGPLv3” link is on it, and no setting allows removing it.
- **ORG-05** — *Given* an SVG file renamed `.png`, *when* the Admin uploads it, *then* 400 (signature not recognised).
- **ORG-11** — *Given* an action due on 7 December and a workstation set to Pacific/Tahiti, *when* it is shown, *then* “07/12/2026”.
- **ORG-12** — *Given* the organisation on Pacific/Tahiti (UTC−10) and an action due on 7 December, *when* it is 2 pm on 7 December in Papeete, *then* the action is not overdue; it is on 8 December at 00:00, Papeete time.
- **ORG-13** — *Given* the organisation on Europe/Paris and a workstation on Indian/Antananarivo, *when* an incident created at 08:12 UTC in winter is shown, *then* “09:12 UTC+1”.
- **ORG-15** — *Given* a service open from 08:00 to 18:00, without a time zone, and the organisation on Europe/Paris, *when* an incident is created at 17:30 Paris time, *then* its SLA only counts 30 minutes before closing.
