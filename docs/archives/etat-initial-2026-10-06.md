# Finding — initial state at 2026-10-06

<sub>[← Documentation](../readme.md)</sub>

> **Archive document, frozen.** Survey of the state of the repository at the time of the move to the
> S-Aloha platform and the setting up of the documentation base. It is not
> updated: what remains true is folded into [`reference/`](../reference/), what remains to be
> done into [`action-plan.md`](../action-plan.md).

## Scope

Problem management application following an old edition of ITIL (5 commits, from the initial base to the
“neutral background” design), restructured on 2026-10-06 into the modular S-Aloha platform
([ADR-0003](../decisions/adr-0003-modular-platform-by-itil-practice.md)) with a
new visual language ([ADR-0005](../decisions/adr-0005-token-based-visual-language-in-native-css.md)).

## Inherited from the first version

### Data

- **No EF migrations**: schema created by `EnsureCreated()` at startup. Any
  change of the model is ignored on an existing database.
- Identities stored as AD strings (`sAMAccountName`, display name) without a reference table:
  an AD rename is not carried over.

### Security

- **Default secrets under version control**: `Jwt:Key`, PostgreSQL password and password
  of the LDAP service account in clear in `backend/appsettings.json` and
  `docker-compose.yml`.
- **LDAP without SSL** by default (port 389): user passwords in clear on the
  network.
- **CORS `AllowAnyOrigin`**.
- **JWT in `sessionStorage`**, exposed to a possible XSS; no revocation before
  expiry (8 h).
- API and **Swagger published** directly on port 8080, over HTTP.
- No limit on the number of sign-in attempts.

### Quality

- **No automated test** (backend or frontend), no CI.
- Statuses and methods stored as free strings (`"En analyse"`, `"FIVE_WHYS"`), without
  an enumeration or a constraint in the database.

### Defects fixed during the restructuring

Found while checking the interface against the real API, fixed on 2026-10-06:

- **Creating the first analysis of a problem**: the analysis was saved but
  the API answered **500** (serialisation cycle `Analysis → Problem → Analyses`).
  Fixed by `ReferenceHandler.IgnoreCycles` in `backend/Program.cs`.
- **“En analyse” and “Erreur connue” badges never coloured**: the generated class
  (`Enanalyse`, `Erreurconnue`) did not match the CSS classes (`EnAnalyse`,
  `ErreurConnue`).
- **Reporting**: a long label shrank the associated bar; bars now aligned
  in a common track.

## Documentation

- Three documents (`README.md`, `docs/rules.md`, `docs/architecture.md`) still describing
  the flat tree `Controllers/`, `Services/`, `pages/` after the restructuring.
- Screenshots older than the new design.
- Reorganisation by kind of document on 2026-10-06
  ([ADR-0002](../decisions/adr-0002-documentation-in-the-repository.md)):
  `rules.md` → `reference/business-rules.md`, `architecture.md` → `reference/architecture.md`,
  creation of `produit`, `base-de-donnees`, `frontend`, `exploitation`, `securite`,
  `glossaire`, of ADRs 0001 to 0005 and of `action-plan.md`; screenshots regenerated.
