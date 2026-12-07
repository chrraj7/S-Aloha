# 2026-12-07 — CodeQL : le C# compilé pour l'analyse

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'analyse CodeQL du C# passe de `build-mode: none` à `build-mode: manual` dans
  [`codeql.yml`](../../../.github/workflows/codeql.yml) : .NET 10 installé, puis construction des
  trois projets de tests, qui référencent les sept projets C# (API, conteneurs `features` et `mcp`,
  agent d'inventaire), sans serveur de compilation partagé. Les workflows et le JavaScript restent
  sans construction. Le nom du contrôle (« Analyze (csharp) ») ne change pas.
- **Pourquoi** : alerte « Low C# analysis quality » de code scanning : sans construction, 78 % des
  appels et 81 % des expressions étaient résolus, sous le seuil de 85 % de CodeQL ; une analyse qui
  devine des types manque des résultats ou en invente.
- **Vérifié** : les trois constructions passent en local (.NET 10.0.115, aucune erreur) ; la
  mesure de qualité se lit dans le journal de l'analyse de la pull request.
- **Documentation** : `docs/reference/architecture.md` (§ Intégration continue),
  `docs/reference/securite.md` (CodeQL)
- **Commit** : CodeQL, C# compilé pour l'analyse
