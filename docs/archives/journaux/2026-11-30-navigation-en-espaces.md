# 2026-11-30 — Navigation en espaces : rail, panneau contextuel, palette « Aller à »

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la barre latérale devient un rail d'espaces de 64 px (Pilotage, Pratiques,
  Projets, Conformité, Assistance, Réglages) et un panneau de 216 px qui montre l'arbre de
  l'espace affiché (NAV-01, NAV-02). Réglages réunit Mon compte, Paramétrage et
  Administration en sous-groupes ; l'espace Assistance réunit les raccourcis du tri assisté,
  de la CMDB assistée et du serveur MCP (NAV-07). Palette « Aller à » (Ctrl K) avec ouverture
  d'une fiche par sa référence (NAV-03), « + Nouveau » par `?nouveau=1` (NAV-05), compteurs
  des files (NAV-04), épinglés et récents dans le navigateur (NAV-06), menu du compte (NAV-08),
  tiroir mobile par espaces (NAV-09). Libellés : « Gestion des services IT », « Amélioration
  continue », « Évaluations », « Conformité » ; page « Jetons d'accès » à part
  (`/preferences/tokens`) ; ancre `#<clé>` sur chaque carte des fonctionnalités optionnelles.
  Deux routes : `GET /api/console/counters`, `GET /api/links/resolve`.
- **Pourquoi** : décision du mainteneur, en séance, après un audit de la barre et trois
  options maquettées ([ADR-0027](../../decisions/adr-0027-navigation-en-espaces.md)) : la
  barre d'un Admin faisait environ 1 180 px pour 690 px visibles en 1440 × 900, et les trois
  fonctionnalités mises en avant étaient les moins visibles du menu.
- **Preuve** : `NavigationTests` (API : compteurs bornés aux périmètres gérés et à la CMDB
  assistée activée, référence résolue dans ses périmètres et 404 ailleurs) ;
  `core/navigation.test.js`, `core/navMemory.test.js`, `Layout.test.jsx`,
  `Layout.rail.test.jsx`, `Layout.palette.test.jsx`, `Layout.perimeter.test.jsx`,
  `Layout.groups.test.jsx` et `Layout.sections.test.jsx` (réécrits pour les espaces),
  `RecordList.nouveau.test.jsx` ; suite Vitest complète et construction de l'interface vertes.
- **Fichiers** : `backend/Core/Pilotage/ConsoleController.cs`,
  `backend/Core/Links/LinksController.cs`, `frontend/src/modules/registry.js`,
  `frontend/src/core/navigation.js`, `frontend/src/core/navMemory.js`,
  `frontend/src/core/useNavCounters.js`, `frontend/src/core/components/Layout.jsx`,
  `frontend/src/core/components/CommandPalette.jsx`, `frontend/src/styles.css`
- **Documentation** : `docs/reference/frontend.md` (Structure, Routes, Registre, Navigation
  cible avec les règles NAV-01 à NAV-09, Design), ADR-0027, `docs/reference/architecture.md`
  (routes), chemins de menu dans `serveur-mcp.md`, `exploitation.md`, `conformite-nis2.md`,
  `evaluations-referentiels-importes.md`, `produit.md`, `plan-action.md`
- **Commit** : PR #446
