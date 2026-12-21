# 2026-12-21 — Maintenance documentaire hebdomadaire

<sub>[← Archives](../readme.md)</sub>

Passe du lundi. Zone vérifiée : semaine 3 du mois, frontend et routes contre `frontend/src`. Dernier passage de la routine : 2026-12-14, soit 29 commits sur `main` depuis (dont la spécification et le premier lot de la continuité des services, F20, la version 1.2.0 et des correctifs de règles).

## Frontend relu contre le code

- **Quoi** : les 53 imports de `App.jsx` et ses routes concordent avec le tableau « Routes » de `frontend.md` (aucune route absente, aucune page citée qui n'existe plus). L'arborescence « Structure » ne montrait pas sept fichiers du socle : `CategoryInput.jsx`, `FeatureGate.jsx`, `KnowledgeSearch.jsx`, `SearchHits.jsx`, `SimilarCases.jsx`, `TypingSuggestions.jsx` (composants) et les crochets `useManagerOn.js` et `useManagesPerimeter.js` ; ils sont ajoutés avec la règle qu'ils servent (ADM-51, OPT-04, KB-04 et RAG-05, RAG-09, RAG-06, RAG-11, PER-06, PER-13). `useCategories.js` figure dans la ligne de `CategoryInput.jsx`.
- **Pourquoi** : contrôle tournant de la semaine 3 : chaque `path` de `App.jsx` cherché dans la table des routes, chaque fichier de `core/` cherché dans la page.
- **Fichiers** : `docs/reference/frontend.md`.
- **Documentation** : `frontend.md` seul ; aucun changement de route ni de page depuis le 2026-12-14 (le seul fichier de `frontend/src` touché est un test, `RecordList.f15.test.jsx`). Les lignes « Capacité de reconstruction » et « Continuité » de la table des fonctions restent 🔜 : l'interface de la continuité n'existe pas encore, seules les règles SCM-34 et SCM-35 sont livrées côté API.
- **Commit** : contrôle de la semaine 3.

## Application mobile

- **Quoi** : le mobile reconnaît les valeurs de l'édition anglaise de S-Aloha (statuts, états de SLA, impact…), lues sur le graphe d'états des incidents avant le premier appel connecté ; essais unitaires seulement, pas encore sur une pile réelle ([S-Aloha Mobile#55](https://github.com/chrraj7/S-Aloha-mobile/pull/55), [#57](https://github.com/chrraj7/S-Aloha-mobile/pull/57)). Ajouté à `produit.md` § Accès et à la ligne « Mobile » du plan d'action. La PR #58 (paquets Expo alignés sur le SDK 58.1.3) ne change aucune fonction.
- **Pourquoi** : une fonction ajoutée au mobile se reporte dans le dépôt public (consigne de la passe).
- **Fichiers** : `docs/reference/produit.md`, `docs/plan-action.md`.
- **Documentation** : les deux pages ; le `README.md` ne détaille pas ces fonctions, il n'est pas modifié.
- **Commit** : S-Aloha Mobile #55, #57.

## Plan d'action recalé sur les issues

- **Quoi** : aucun passage à corriger. Le plan cite #735 comme origine de la spécification de la continuité (fermée le 2026-12-18, terminée par #736) sans la présenter comme ouverte ; les trois issues ouvertes (#502, #503, #531) sont présentées comme ouvertes. Le bloc « Prochaine séance » n'a pas changé : sa date reste celle de la dernière mise à jour.
- **Pourquoi** : décision du 2026-11-04, le plan est recalé sur l'état des issues à chaque passe.
- **Fichiers** : `docs/plan-action.md` (ligne « Mobile » seulement, voir ci-dessus).
- **Documentation** : le plan d'action.
- **Commit** : recalage de la semaine.
- **Issues citées par le plan** : 117 numéros relus. Ouvertes : #502, #503, #531. Fermées, par date de clôture (PR : pull request) :
  - 2026-10-06 : PR #2, PR #4, PR #5, PR #8, PR #9, PR #11, PR #12, PR #13, PR #16, PR #17, PR #18, PR #19, PR #20, PR #31, PR #33, PR #34
  - 2026-10-07 : #26, PR #42
  - 2026-10-08 : PR #47, PR #48, PR #50, PR #51, PR #52
  - 2026-10-10 : PR #53, PR #54
  - 2026-10-12 : #25
  - 2026-10-23 : #124, PR #172
  - 2026-10-26 : #120
  - 2026-11-03 : #121, #122, #123, #125
  - 2026-11-10 : PR #289
  - 2026-11-23 : #363, #364, PR #377, PR #391
  - 2026-11-24 : #126, #280, #362, #365, #366, #367, #368, PR #399, PR #404, PR #406, PR #407, PR #411, PR #415, PR #418, PR #419, PR #421, PR #422, PR #423, #426, PR #434
  - 2026-11-30 : PR #446, #449, PR #456, PR #457, PR #458
  - 2026-12-01 : #448, #455, PR #469, PR #471
  - 2026-12-05 : #472, #473, #474, #475, #476, #477, #479, #480, #481, #482, #485, PR #487, PR #488, PR #489, PR #490, PR #491, PR #492, PR #493, PR #494, PR #495, PR #496, PR #497, PR #499, PR #507, PR #509
  - 2026-12-07 : PR #508, PR #510, PR #515, PR #523, PR #524, PR #525
  - 2026-12-09 : #478, PR #533, PR #544, PR #550
  - 2026-12-10 : PR #554
  - 2026-12-11 : #504, PR #569, PR #570
  - 2026-12-12 : #527, #530, PR #571, PR #579, PR #595, PR #596
  - 2026-12-18 : #735, PR #736
