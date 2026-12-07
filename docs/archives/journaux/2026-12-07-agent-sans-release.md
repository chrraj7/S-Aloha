# 2026-12-07 — Pas de nouvelle version : l'agent d'inventaire sur `main`

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la page « Agent d'inventaire » dit où trouver l'agent tant qu'aucune release ne le
  porte : l'agent et son API (CFG-58 à CFG-64) sont arrivés après la v1.1.0 ; l'API est dans les
  images `edge`, l'agent se construit depuis les sources ; une installation en v1.1.0 n'a pas les
  routes `/api/agent/…`. Les exemples de version passent de « 1.2.0 » à `X.Y.Z` (page de l'agent,
  `scripts/publier-agent.sh`, projet de l'agent). Le plan d'action note la décision.
- **Pourquoi** : décision du mainteneur du 2026-12-07 : pas de nouvelle version, S-Aloha reste en
  v1.1.0 avec les nouveautés sur `main`.
- **Fichiers** : `scripts/publier-agent.sh`, `agent/SAloha.Agent/SAloha.Agent.csproj` (commentaires)
- **Documentation** : `docs/reference/agent-d-inventaire.md` (§ 6), `docs/plan-action.md` (Versions)
- **Commit** : agent sans release
