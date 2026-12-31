# 2026-12-31 — Agent d'inventaire : un poste réenrôlé repasse le contrôle du numéro de série et de la MAC (CFG-60)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le premier rapport d'une identité réenrôlée, qui reprend l'actif du poste, est comparé au CI rapproché
  (numéro de série, adresses MAC de toutes ses cartes) ; s'ils divergent, l'actif passe En conflit et le CI reste
  tel quel. Sur un actif non rapproché, le rapport d'un agent est comparé au CI trouvé quelle que soit la règle de
  rapprochement (numéro de série, MAC ou nom), et non plus seulement par le nom.
- **Pourquoi** : l'actif hérité du réenrôlement était exempté du contrôle, et l'actif garde le numéro de série du
  premier rapport (`Merge` ne le remplace pas) : un rapport qui ne le donnait plus restait rapproché par lui.
- **Fichiers** : `backend/Modules/ServiceConfigurationManagement/Discovery/MatchingEngine.cs`,
  `tests/Tafarina.Api.Tests/InventoryAgentTests.cs`.
- **Documentation** : `docs/reference/processus/gestion-de-la-configuration.md` (CFG-60).
- **Vérifié** : `CFG_60_un_agent_reenrole_repasse_le_controle_du_numero_de_serie_et_de_la_MAC` (autre numéro de
  série ; autre carte sans numéro de série ; témoin du même poste réinstallé) échoue sur `main` pour les deux
  premiers cas (le CI prend l'adresse du rapport) et passe avec la correction ; le second rapport reste en conflit.
- **Reste** : un réenrôlement sous un nom déjà connu du périmètre attendra l'accord d'un gestionnaire (CFG-59), en
  deux étapes à suivre : l'API, puis la page des agents.
- **Commit** : CFG-60, contrôle du numéro de série et de la MAC sur l'actif d'un poste réenrôlé.
