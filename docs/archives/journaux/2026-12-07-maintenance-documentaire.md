# 2026-12-07 — Maintenance documentaire du soir : plan d'action revérifié après F16 et F17

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : passe de la routine documentaire après les fusions du jour (#523 à #526) ; chaque point
  en attente du plan d'action revérifié sur GitHub et dans le dépôt.
  - **Soldé du plan d'action** : l'**avis de sécurité** de la v1.0.0,
    [GHSA-56wm-r36c-2wc6](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-56wm-r36c-2wc6) (CFG-46), publié le
    2026-12-07 ; l'**aperçu social** du dépôt, qui est bien l'image de partage du 2026-12-01 (empreinte
    SHA-256 identique à `docs/screenshots/partage-1280x640.png`).
  - **Captures** : aucune refaite depuis le 2026-12-01 ; la liste à refaire est complétée de la synthèse
    NIS 2 (18, règle de maturité, #507) et de la découverte du réseau (25, agents d'inventaire, #509), et
    d'une capture nouvelle d'Administration › Organisation ; la connexion (01) et la panne probable (27)
    sont inchangées, l'image de partage n'est donc pas à refaire.
  - **Suites préparées** : WinRM (CFG-57) confié à un contributeur disposant d'un Windows Server, par
    l'issue *help wanted* [#531](https://github.com/chrraj7/S-Aloha/issues/531) ; application mobile éprouvée contre la v1.1.0, la dernière publiée, puis version
    compatible nommée dans son README.
  - **Reste du plan** réécrit : l'agent d'inventaire et l'organisation sont faits ; restent la rédaction
    assistée (F17, code après le lancement), les good first issues (#478, #502 à #504, #527 à #530),
    Q5 (#519), l'action de l'exploitant et la communauté, lancement compris (12 au 26 janvier 2027).
  - **Tableau public du projet** ([S-Aloha — feuille de route](https://github.com/users/chrraj7/projects/3)) aligné
    sur le plan : F12 marqué abandonné, F13 phase 4 fait, cartes F16 (faite) et F17 (à faire), captures et
    WinRM ajoutées (la carte WinRM remplacée par l'issue #531), good first issues #527 à #530 ajoutées. Feuille de route de l'application mobile :
    organisation et essai de compatibilité ajoutés (S-Aloha Mobile, PR #9).
  - **Référence** : `architecture.md` (dossier `Core/Organisation`, routes de l'organisation, absents
    depuis #523) ; `exploitation.md` (image `ollama/ollama:0.40.20`, montée par #514) ; README (organisation
    dans les fonctionnalités, feuille de route avec la rédaction assistée, partie anglaise) ; synthèse
    des règles datée du 2026-12-07.
- **Vérifié** : 472 règles ✅ et 14 🔜 recomptées sur les tableaux de règles, conformes à la synthèse ;
  avis de sécurité et aperçu social lus sur GitHub ; dernières fusions de la Vigie et de la base de
  connaissance des agents à jour.
- **Documentation** : `docs/plan-action.md`, `docs/reference/architecture.md`,
  `docs/reference/exploitation.md`, `docs/reference/processus/readme.md`, `README.md`
- **Commit** : maintenance documentaire du 2026-12-07 (soir)
