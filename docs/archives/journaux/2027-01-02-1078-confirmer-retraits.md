# 2027-01-02 — Interface : retirer une action libre ou un logo se confirme (#1078)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : « Retirer l'action » d'un plan d'exercice (`ExercisePlan.jsx`, action libre) et « Retirer le logo » clair
  ou sombre (`Organisation.jsx`) ouvrent `confirmAction` : le titre nomme l'élément (« Retirer l'action « Prévenir les
  métiers » ? », « Retirer le logo clair ? »), le bouton « Retirer » est rouge, « Annuler » ne retire rien. Aucun
  appel d'API nouveau.
- **Pourquoi** : #1078 — suite de #943 (option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/943#issuecomment-8306929288)) :
  ces deux retraits s'enregistraient au premier clic, l'action libre avec ce qui y était saisi, le logo avec son
  fichier. Les retraits qui ne modifient qu'un formulaire pas encore enregistré restent sans confirmation.
- **Fichiers** : les deux pages, `ExerciseTabs.test.jsx`, `organisation.identite.test.jsx`, `frontend.md`.
- **Vérifié** : `ExerciseTabs.test.jsx` (SCM-12, action libre) et `organisation.identite.test.jsx` (logo clair) :
  « Annuler » ne retire rien, « Retirer » retire — deux rouges sur `main` 9b12651, verts sur la branche ; suite Vitest
  entière verte.
- **Commit** : correction de #1078.
