# 2026-11-24 — S1: the password of the directory service account comes from the environment

<sub>[← Archives](../readme.md)</sub>

- **What**: `docker-compose.yml` reads `Ldap__BindPassword` from `LDAP_BIND_PASSWORD`, empty by
  default, like `POSTGRES_PASSWORD`, `JWT_KEY` and `DISCOVERY_VAULT_KEY` since #289: the
  file no longer carries any sample secret. S7 now also refuses an empty `BindPassword`
  outside development: a simple bind without a password is an anonymous bind
  (RFC 4513 § 5.1.2), which some directories accept, and the directory's health check
  would have taken it for the service account. The demo keeps its service account
  (`Demo-Service-2026`, demo directory); a user's sign-in already refused
  an empty password (400).
- **Why**: remainder of the *code* part of S1 (action plan § 5), noted in #289; S1 is
  part of the scope of the stable version v1.0.0.
- **Proof**: `ComposeSecretsTests.S1_le_mot_de_passe_du_compte_de_service_vient_de_l_environnement_et_vide_il_est_refuse`,
  red on `main` (sample value in the compose file), green with the change; tests
  `ComposeSecretsTests` and S7 of `SecurityStartupTests`: 7 green. No startup of the API
  outside the demo in the CI (Recette on the demo compose file).
- **Files**: `docker-compose.yml`, `backend/Core/Auth/SampleSecrets.cs`,
  `tests/SAloha.Api.Tests/ComposeSecretsTests.cs`
- **Documentation**: `docs/reference/operations.md` (§ Secrets, configuration),
  `docs/reference/security.md` (secrets), `README.md` (integration with the company),
  `docs/action-plan.md` (S1: code part done); note `changelog.d/s1-mot-de-passe-ldap.md`
- **Settled from the action plan**: code part of S1; the operator's action remains.
- **Commit**: S1
