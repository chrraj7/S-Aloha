# 2026-12-07 — Organisation (F16, 1b): the organisation's identity

<sub>[← Archives](../readme.md)</sub>

- **What**: last code step of workstream [F16](../../action-plan.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-organisation-identity-and-time.md)), after the time on the API side
  ([journal](2026-12-07-org-heure-api.md)) and on the interface side ([journal](2026-12-07-org-heure-interface.md));
  the seven rules of identity done, ORG-01 to ORG-07: all the specified rules are done
  (472 ✅).
  - **API**: name, short name, sign-in message and support contact in `OrganisationSettings`;
    logos in a separate table (`OrganisationLogos`, one per theme), migration `OrganisationIdentity`.
    `LogoImage` recognises PNG and WebP (VP8, VP8L, VP8X) by their signature and reads their dimensions
    from the header, without a library; SVG and any other format are refused. `GET /api/organisation`
    returns the public identity, `GET /api/organisation/logo` serves a logo with its type, `nosniff` and a
    long cache as long as its hash does not change. `PUT /api/admin/settings/organisation` leaves
    an absent field unchanged: each card of the page is saved separately.
  - **Emails**: subject “<short name>: …” (“S-Aloha” without a setting), trial included; footer that names
    S-Aloha and the support.
  - **Interface**: `core/organisation.js` keeps the organisation read without signing in and reads it again after a
    setting; `OrganisationBrand.jsx` carries the co-branding — logo instead of the emblem in the rail, the
    drawer and the mobile bar, name at the top of the panel with “S-Aloha” below, tab title
    (“Papeete · S-Aloha”), sign-in card (logo of the theme, name, “with S-Aloha”, message, support),
    support contact on the error pages. The brand panel of the sign-in page and the “Source
    code · AGPLv3” link do not change. Administration › Organisation: “Identity” card with upload and
    removal of logos, and preview of the panel and of the sign-in card in light and dark.
- **Why**: that everyone recognises their organisation's tool, without erasing S-Aloha (co-branding,
  decision of 2026-12-07; the link to the source code is required by the AGPL).
- **Found on the way, fixed in the same PR**: notification emails still gave
  times in UTC (now those of the organisation, time zone named); the “Reference” filter
  of the audit log, case-sensitive, did not find a setting (“Organisation”, “Messagerie”).
- **Tests**: API, `OrganisationTests` (identity set, bounds and formats refused, absent field
  unchanged, public reading limited to its fields; SVG logo renamed `.png`, too small, too large,
  too heavy, unknown theme, refused; PNG and WebP accepted by their signature, served with `nosniff`;
  removal; log without content) and `PlatformSettingsTests` (subject of the trial email); interface,
  `core/organisation.identite.test.jsx` (without a setting nothing changes, tab, panel, sign-in and link
  of the source code, logo per theme, support link http(s) only, error page,
  administration page).
- **Documentation**: `docs/reference/organisation.md`, `practices/readme.md` (summary: 472 ✅, no
  🔜), `frontend.md`, `administration.md`, `database.md`, `security.md`, `business-rules.md`
  (SOC-22), `docs/action-plan.md`, note `changelog.d/org-01-07.md`
- **Next**: a screenshot of Administration › Organisation (at the maintainer's request), an issue in
  S-Aloha Mobile to read the name and the logo; the regulatory identity (step 2) with a real need.
- **Commit**: identity of the organisation (ORG-01 to ORG-07), PR #525
