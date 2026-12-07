# 2026-12-07 — `dotnet format` en CI (Q5)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `.editorconfig` à la racine, pour les seuls fichiers C# : 4 espaces, et les réglages qui
  gardent le style compact du code (membres d'initialiseur et de type anonyme sur une ligne,
  instructions et blocs courts sur une ligne, contenu d'un `case { … }` au niveau du `case`). Code
  C# reformaté par `dotnet format whitespace --folder` : 46 fichiers, blancs seulement. Le job API
  de la CI commence par `dotnet format whitespace --folder --verify-no-changes`.
- **Pourquoi** : reste de Q5 ([audit du 2026-10-16](../audit-code-2026-10-16.md) § 8). Décision du
  mainteneur du 2026-12-07 : « reformater et imposer ». Les règles par défaut éclataient le style du
  code (62 fichiers du seul backend, plus de 1 000 lignes) ; avec ce `.editorconfig`, 317 écarts.
  Une variante « accolades en ligne pour les initialiseurs et les lambdas » en faisait 1 129 :
  écartée.
- **Essais** : pour chaque fichier modifié, le contenu sans aucun blanc est identique avant et
  après (aucun jeton changé), BOM et fins de ligne inchangés ; `--verify-no-changes` à 0 écart ;
  suites de l'API, des conteneurs et de l'agent vertes ; actionlint et zizmor sans constat.
- **Fusion** : après les PR des contributeurs sur #503 et #504, qui touchent les mêmes fichiers.
- **Fichiers** : `.editorconfig`, `.github/workflows/ci.yml` (étiquette `outillage`), 46 fichiers C#
  (étiquette `preuve-non-requise` : aucun comportement changé)
- **Documentation** : `docs/reference/architecture.md` (§ 9, intégration continue),
  `CONTRIBUTING.md`, `docs/plan-action.md` (Q5 soldé)
- **Commit** : Q5, dotnet format
