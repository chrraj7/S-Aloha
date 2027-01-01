# 2027-01-01 — Un article publié garde sa date de revue (KB-03, #930)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs` : `CheckStatusAsync` refuse (400 « Un article publié porte sa date de revue ») l'envoi qui laisse un article Publié sans date de revue ; la publication la fixe toujours d'elle-même (KB-11), et un article archivé peut la perdre.
  - `tests/Tafarina.Api.Tests/KnowledgeTests.cs` : `KB_03_un_article_publie_ne_se_vide_pas_de_sa_date_de_revue`, rouge sur `main` (200, date vidée).
  - Tests dont le `PUT` d'un article publié omettait `reviewDate` : la date est renvoyée, comme le fait le formulaire (`KnowledgeTests.KB_03_un_tiers_…`, `KnowledgeLot3Tests`, `ItilModulesTests.F9_…`, `SearchTests.ADM_20_…`).
  - `docs/reference/processus/gestion-des-connaissances.md` : énoncé de KB-03 tel que la décision l'écrit, et son critère d'acceptation.
- **Pourquoi** : scénario 3 de l'issue #930 (décision du mainteneur du 2026-12-31, option A) ; les scénarios 1 et 2 ont été livrés par #987.
- **Vérifié** : `dotnet test` de l'API (713 verts ; les 10 échecs de `SshAgentTests` et `SnmpAgentTests` sont ceux de l'environnement, à l'identique sur `main`), `scripts/check-docs.py`, `scripts/check-hygiene.py`, `dotnet format whitespace --verify-no-changes`.
- **Commit** : correction de #930 (scénario 3).
