# 2026-12-10 — Sécurité : registre des failles corrigées, CVE-2026-128145 consignée

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `securite.md` gagne une section « Failles corrigées ». Chaque ligne donne l'avis, le composant, la
  gravité, les versions touchées, la version corrigée et ce que fait l'exploitant. Deux entrées :
  - **CVE-2026-128145**, déni de service de .NET, corrigé par #552 le même jour.
    - **Touchées** : les images publiées v1.0.0 et v1.1.0. Elles embarquent la dépendance de l'API
      `Microsoft.Bcl.Cryptography` 10.0.2 et le runtime .NET 10.0.15.
    - **Corrigé dans** : `main` et les images `edge` construites depuis. L'image `mcr.microsoft.com/dotnet/aspnet:10.0`
      est passée en 10.0.16 le même jour.
    - **Pour l'exploitant** : passer aux images `edge`, ou reconstruire depuis `main` ; la prochaine version
      publiée portera le correctif.
  - **GHSA-56wm-r36c-2wc6**, coffre de la découverte (CFG-46), corrigé par la v1.1.0. La conduite à tenir est
    reprise de l'avis publié.
- **Pourquoi** : demande du mainteneur (« n'oublie pas de consigner cette correction CVE dans la sécurité »).
- **Documentation** : `docs/reference/securite.md`.
- **Commit** : registre des failles corrigées (CVE-2026-128145, GHSA-56wm-r36c-2wc6)
