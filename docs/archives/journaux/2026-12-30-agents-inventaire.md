# 2026-12-30 — Agents d'inventaire : le poste enrôlé, et lui seul (CFG-59, CFG-60)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : un agent ne décrit que le poste où il est enrôlé ; un rapport qui désigne un autre équipement met l'actif du poste
  En conflit, à trancher par un gestionnaire, sans rien changer d'autre. La mise à jour d'un CI rapproché est au nom de
  l'agent dans le journal d'audit. Le nombre d'enrôlements d'un jeton tient aussi quand les postes s'enrôlent en même
  temps, et un jeton valable passe malgré les refus d'autres postes vus sous la même adresse.
- **Pourquoi** : rapprochement plus sûr, déploiement en masse derrière un proxy, écritures attribuées.
- **Fichiers** : `AgentsController.cs`, `MatchingEngine.cs`, `AuditInterceptor.cs`, `InventoryAgentTests.cs`.
- **Documentation** : CFG-59, CFG-60 et son critère dans la référence de la pratique ; surface exposée dans `securite.md`, `agent-d-inventaire.md`. Un poste
  renommé est à réenrôler.
- **Vérifié** : tests dans `InventoryAgentTests.cs` : enrôlements simultanés, trois rapports au nom d'un autre poste, CI tenu à jour.
- **Commit** : rapports d'agent limités au poste enrôlé, enrôlements comptés en base (CFG-59, CFG-60).
