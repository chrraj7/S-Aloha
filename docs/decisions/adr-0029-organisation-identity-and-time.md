# ADR-0029 — Identity and time of the organisation, set by the Admin

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-12-07
- **Status**: proposed
- **Decision-maker**: Leipa

## Context

S-Aloha has no notion of an organisation. Its name is hard-coded in the interface and in
the emails; no logo can be set. Time comes from four sources that do not agree:

- the server calculates "today" in UTC (`DateTime.UtcNow.Date`, about twenty
  places: console, reporting, overdue "from the next day", review date of an
  article, year of the references);
- the interface shows the times in the browser's time zone, and also converts dates without
  a time, stored at midnight UTC: west of Greenwich, a due date shows as the day before;
- a service without a time zone counts its SLAs in UTC ([SLM-14](../reference/practices/service-level-management.md));
- the discovery's windows follow an environment variable (`Discovery:TimeZone`).

In Papeete (UTC−10), an action thus becomes "overdue" at 14:00 on the very day of its due date;
in a team spread between Paris and Mahajanga, the same displayed time does not designate the same
instant for everyone. The daily email digest leaves 24 hours after the previous one, at a
time that drifts.

## Decision

1. **An Admin setting**, Administration › Organisation, a single row in the database like the
   mail settings ([ADM-60](../reference/administration.md#7-mail-and-storage)), recorded in the
   audit log. Two blocks in this version: **Identity** and **Time**. Rule
   prefix: **ORG**.
2. **Without a setting, nothing changes on screen**: without a name, the interface says "S-Aloha" and
   "IT service management"; without a logo, it shows the emblem. The time zone, however, takes a
   value as soon as the upgrade is made (point 4).
3. **Co-branding, not white-labelling.** The organisation's name and logo come
   first (navigation panel, sign-in page, tab title, email subject);
   "S-Aloha" remains named; the "Source code · AGPLv3" link cannot be set
   ([ADR-0006](adr-0006-agplv3-licence.md): section 13, and the legal notices of any
   interactive interface, section 5 d).
4. **One reference time: the organisation's.** Instants remain stored in UTC.
   "Today", overdue items, the reporting's bounds, the year of the references, the daily
   digest and the discovery's windows are calculated in the organisation's time zone;
   all times are shown in this time zone, **for all users**, with the
   offset when the workstation is elsewhere. A **calendar date** (due date, review date,
   public holiday) has no time zone: it is never converted. At the upgrade, the time zone
   is `Discovery:TimeZone` if it is set, otherwise `Europe/Paris`.
5. **A service without a time zone follows the organisation's**, and no longer UTC; the
   changelog announces it.
6. **Risk-free logo**: PNG or WebP (never SVG, which can carry script), 512 KB at most,
   type checked on the content; kept in the database, not in the S3 storage, which is optional;
   served by the application, without changing the CSP ([ADR-0018](adr-0018-token-in-httponly-cookie-and-csp.md)).
7. **Readable without signing in**: the sign-in page and the mobile application read the name, the
   logo, the message and the contact through a public route, which returns nothing else.

## Consequences

- About twenty calls to `DateTime.UtcNow.Date` go through an organisation clock;
  the tests cover a time zone to the west (UTC−10) and one to the east (UTC+11).
- Every displayed date already goes through `frontend/src/core/fields.js` (finding 93 of F15): the
  time zone is applied there in a single place; calendar dates have their own function there.
- "Date and time" fields are entered in the organisation's time zone, whatever
  the workstation.
- The API's image must carry the time zone database (tzdata); a time zone that cannot be found puts the
  Health page in "Degraded", never a silent fallback on UTC.
- `Discovery:TimeZone` is now used only for the initial value; it leaves the operations
  documentation at the next version.
- The SLAs of a service without a time zone are now counted in the organisation's hours.

## Alternatives considered

- **Complete white-labelling** (S-Aloha never named) — set aside by the maintainer: the licence
  requires the legal notices and access to the code anyway; a fork can always change
  everything, the setting does not have to make it easier.
- **Times in the workstation's time zone** (current behaviour) — set aside: in a distributed team, the
  same displayed time does not designate the same instant; exchanges ("restored at 09:12")
  become ambiguous.
- **A time zone preference per user** — postponed: to be added if a real need
  appears; the displayed offset is enough to remove the ambiguity.
- **One time zone per perimeter** (one site, one time zone) — postponed: the services already carry
  theirs for the SLAs; a second level would complicate every day calculation.
- **Logo in the S3 storage** — set aside: the storage is optional, the sign-in page must not
  depend on it.
- **SVG accepted after sanitising** — set aside for this version: an SVG sanitiser is one more
  surface, for a small gain.
- **Regulatory identity** (company name, legal identifier, default NIS 2 category,
  CISO and DPO contacts) — postponed to a second batch, with a real need from the NIS 2 assessments
  or the notifications.
