# 2026-12-26 — Socle : un registre lu sans `page` s'arrête à 1 000 lignes

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/<registre>` sans `page` (socle commun, `RecordController.List`) rend au plus 1 000 lignes,
  les premières dans l'ordre demandé (du plus récent au plus ancien par défaut), et le total dans l'en-tête
  `X-Total-Count`, comme une page ; le plafond vaut aussi pour une vue à filtre calculé (« SLA en risque »).
  Avec `page`, rien ne change. La règle SOC-11 et l'architecture (§ `RecordController`) le disent.
- **Pourquoi** : une seule lecture d'un gros registre tenait toutes ses lignes en mémoire. L'interface et
  l'application mobile paginent déjà ; la recherche du serveur MCP (`q`) reste sous le plafond. Un client direct
  qui veut tout lit `X-Total-Count` et pagine. Décision du mainteneur du 2026-12-26 (plafond plutôt que pagination
  imposée).
- **Vérifié** : test d'API `RegistreF15Tests.SOC_11_un_registre_lu_sans_page_s_arrete_au_plafond_avec_son_total`
  (1 005 incidents : 1 000 rendus, total 1 005, les cinq plus anciens hors de la réponse, même plafond sous
  `sla=risque`), rouge avant la correction, vert après ; `RegistreF15Tests.F15_…` attend désormais le total sans
  `page`. Suite d'API complète : 629 verts, les 10 échecs connus de `SshAgentTests` et `SnmpAgentTests`
  (conteneur de test sans réseau, à l'identique sur `main`) ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : plafond d'un registre lu sans `page` (SOC-11).
