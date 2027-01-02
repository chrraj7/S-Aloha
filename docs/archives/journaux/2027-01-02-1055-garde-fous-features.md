# 2027-01-02 — Garde-fous : les images features et mcp sont de la chaîne de construction (#1055)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `scripts/garde-fous.py` range dans `SENSIBLE` `features/*/Dockerfile` et `features/*/*.csproj`. Une PR
  qui change le `Dockerfile` ou le projet .NET du conteneur `features` ou `mcp` est désormais classée
  `risque-sensible`, comme pour l'API. Le reste de `features/` reste `risque-code`.
- **Pourquoi** : #1055 — ces deux images se publient à chaque version comme celle de l'API, et `mcp` est servi aux
  utilisateurs sur `/mcp`. Une mise à jour Dependabot de leur image de base ou d'un paquet NuGet était pourtant
  `risque-code`, donc fusionnable sans la relecture d'une PR sensible.
- **Fichiers** : `scripts/garde-fous.py` (outillage : la PR attend l'accord du mainteneur).
- **Documentation** : `architecture.md`, paragraphe de Garde-fous.
- **Vérifié** : dans une copie du dépôt, un commit d'une ligne par fichier, puis `garde-fous.py <base> HEAD --risque`.
  `features/Tafarina.Mcp/Dockerfile`, `features/Tafarina.Features/Tafarina.Features.csproj` et
  `features/Tafarina.Mcp/Tafarina.Mcp.csproj` passent de `risque-code` (script de `main`) à `risque-sensible`.
  `backend/Dockerfile` reste `risque-sensible`, et un fichier `.cs` de `features/Tafarina.Mcp` reste `risque-code`.
- **Commit** : correction de #1055.
