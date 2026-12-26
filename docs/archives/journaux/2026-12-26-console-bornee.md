# 2026-12-26 — Console : chaque liste bornée côté serveur, comptée en base

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/console` compte et coupe en base les listes les plus longues (CI à vérifier, décisions en
  attente, revues échues, problèmes à qualifier, analyses sans cause racine, erreurs connues sans action, actions en
  retard, incidents majeurs, mes CI à vérifier), au lieu de les lire entières puis de les couper. Sans `limit`
  (« Voir les N », serveur MCP, application mobile), chaque liste s'arrête à 1 000 lignes, et la réponse porte
  désormais ses totaux (`totals`). Quand la borne joue, la console le dit (« Les 1 000 premières sur N : la suite se
  lit dans le registre ») au lieu de proposer de la recharger. Les listes que l'API trie selon une règle calculée
  hors de la base (tests de restauration à refaire, d'après la carte des services ; SLA en risque ; demandes en
  retard) restent calculées en mémoire, puis bornées de même.
- **Pourquoi** : issue #823 (option B, décision du mainteneur du 2026-12-26). Sur une base volumineuse (8 510 CI à
  vérifier, 4 386 décisions), chaque ouverture durait de 0,7 à 2,2 s, et le clic sur « Voir les N » rendait jusqu'à
  3,6 Mo.
- **Vérifié** : test d'API
  `ConsoleF15Tests.Issue_823_la_console_entiere_borne_chaque_liste_a_1000_lignes_et_rend_son_total` (1 003 CI à
  vérifier : 1 000 lignes, total 1 003, les plus anciens d'abord ; même total avec `limit=5`), rouge sur `main`, vert
  après ; test d'interface `Console.f15.test.jsx` (« #823 : entière, une liste coupée… »), rouge sur `main`, vert
  après ; suite d'API complète : 629 verts et les 10 échecs connus de l'environnement (SSH, SNMP) ; `npx vitest run`,
  `npx vite build`, `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #823.
