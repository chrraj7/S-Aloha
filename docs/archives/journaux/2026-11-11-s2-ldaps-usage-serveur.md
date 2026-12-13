# 2026-11-11 — S2: LDAPS requires the “server authentication” usage with the directory's authority

<sub>[← Archives](../readme.md)</sub>

- **What**: with `Ldap:CaCertificatePath`, `LdapTls.Accepts` rebuilds the chain of the
  domain controller requiring the extended usage “server authentication”
  (1.3.6.1.5.5.7.3.1); a certificate from the authority issued for another usage is refused.
- **Why**: the system's validation, which the configured authority replaces for the chain
  only, requires this usage; the fallback must keep the same requirement (complement to S2).
- **Checked**: the test `Un_certificat_de_l_autorite_sans_usage_serveur_est_refuse` fails
  without the fix and passes with it; the other `LdapTlsTests` stay green.
- **Files**: `backend/Core/Auth/LdapTls.cs`, `tests/SAloha.Api.Tests/LdapTlsTests.cs`
- **Documentation**: operations (§ LDAPS)
- **Commit**: S2, usage of the LDAPS certificate
