# 2027-01-02 — Interface : les retraits de la configuration, de la continuité et des demandes passent en contour rouge (#976, partie 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : huit boutons de suppression ou de retrait passent de `btn ghost small` à `btn ghost small danger` —
  « Supprimer » une tâche de scan, « Supprimer » un identifiant et « Retirer » (`DiscoverySettings.jsx`), « Retirer la
  suite » d'un constat et « Retirer » un constat (`ExerciseFindings.jsx` ; le second, absent de l'issue, est le même
  geste dans la même rangée), « Retirer l'action » libre du plan (`ExercisePlan.jsx`), « Retirer » le responsable choisi
  (`Preparation.jsx`) et « Retirer » une tâche du modèle de demande (`RequestCatalog.jsx`). Les actions voisines
  (« Modifier », « Accepter », « Relier… », « + Ajouter une tâche ») gardent le bleu.
- **Pourquoi** : #976 — `frontend.md` § Design veut une suppression ou un retrait dans une rangée d'actions en contour
  rouge, jamais au bleu d'une action ordinaire. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/976#issuecomment-8306931200) :
  deux PR ; celle-ci, la seconde, porte la configuration, la continuité et les demandes (la première : #1071).
- **Laissés tels quels** : « Oublier » une clé d'hôte, « Révoquer » un jeton ou un agent, « Refuser » un agent
  (`DiscoverySettings.jsx`), « Révoquer » un jeton d'accès (`AccessTokens.jsx`), « Supprimer » un périmètre
  (`PerimeterDetail.jsx`, `btn ghost push-right`) : hors de la liste de l'issue et de la décision, signalés à la revue.
- **Fichiers** : les cinq composants, `Retraits.suite.test.jsx`.
- **Vérifié** : `frontend/src/core/components/Retraits.suite.test.jsx` (tâche du modèle de demande ; « Retirer la
  suite » et « Retirer » un constat, « Accepter » et « Relier… » sans) — deux rouges sur `main` b720287, verts sur la
  branche ; la recherche de l'issue (`git grep -nP 'className="btn ghost( small)?"(.(?!danger))*?>\s*(−\s*)?(Supprimer|Retirer|Détacher|×)'`)
  ne sort plus rien.
- **Commit** : correction de #976, partie 2.
