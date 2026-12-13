# 2026-12-11 — The mobile application reads the organisation

<sub>[← Archives](../readme.md)</sub>

- **What**: [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) reads `GET /api/organisation` at launch,
  before sign-in (S-Aloha Mobile#13, issue #8 closed): co-branded sign-in screen when the
  organisation has set its identity (logo, dark first then light, kept in its proportions;
  name, "with S-Aloha"; message; support contact as email, phone and link actions), short name
  in the home screen header; "Source code · AGPLv3" becomes a link. Without settings, or against
  v1.1.1 which does not have the route (404), the screens remain those of S-Aloha (ORG-02).
- **Verified**: the application's client run by Node.js against real APIs (`edge` without settings,
  v1.1.1, unreachable server, then `edge` configured through the administration API with a logo);
  web export of the application captured at 390 × 844 (square logo and wide logo, v1.1.1). The
  screens were not launched on a device.
- **Remaining**: the application does not yet display any time; the time zone rule (ORG-11, ORG-13)
  is written in its architecture and awaits the first screen that shows one.
- **Documentation**: `docs/action-plan.md` (pending actions, § F16), `docs/reference/product.md`
- **Commit**: The mobile application reads the organisation
