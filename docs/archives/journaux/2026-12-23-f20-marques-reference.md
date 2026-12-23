# 2026-12-23 — Continuité des services : sept marques « à venir » hors des références de pratique

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : marques 🔜 de la continuité des services (F20) devenues fausses hors de `docs/reference/processus/` :
  dans la référence de l'interface, l'ordre du cycle de vie ne marque plus la continuité « (🔜) », et les écrans de
  conduite en direct (SCM-13 à SCM-15, SCM-25, SCM-26), de préparation (SCM-41, SCM-42) et les listes de la
  console (SCM-21, SCM-22, SCM-37) sont ✅ (2026-12-21) ; la cartographie ne marque plus la continuité « (🔜) » ;
  la rédaction assistée dit SCM-50 ✅ et SCM-51 🔜 en partie (calibrage à mesurer) ; le serveur MCP ne range plus
  l'outil `reconstruction_capacity` « hors de cette version » (il est déjà dans ses outils et dans MCP-05).
- **Pourquoi** : les règles citées sont ✅ dans la référence de la continuité, et l'écran ou l'outil est servi :
  `ExerciseConduct.jsx`, `Preparation.jsx`, `OfflineKit.jsx`, entrée « Continuité » de
  `frontend/src/modules/registry.js`, listes `continuityUrgent` et `continuityFollowUps` de la console
  (`Console.continuity.test.jsx`), outil `reconstruction_capacity` de `features/SAloha.Mcp/ReadTools.cs`
  (`McpServerTests.cs`, liste des huit outils).
- **Vérifié** : `grep` des fichiers ci-dessus ; l'édition anglaise ne porte pas encore F20 ;
  `python3 scripts/check-docs.py` sans erreur. Aucun code touché.
- **Commit** : marques fausses de la continuité des services hors des références de pratique, F20 (plan d'action,
  point 3).
