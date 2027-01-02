# 2027-01-02 — Navigation : épinglés et récents par compte (NAV-06)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `frontend/src/core/navMemory.js` garde les épinglés et les récents sous une clé par compte
  (`tafarina-nav-pinned:<compte>`, `tafarina-nav-recent:<compte>`, le compte lu dans la session) ; la mémoire du module
  se relit quand le compte change et à la fin de la session (`onSessionEnd`) ; les anciennes listes communes sont
  effacées ; sans compte connecté, rien ne s'écrit.
- **Pourquoi** : NAV-06, décision du mainteneur du 2027-01-02 (énoncé complété) — sur un poste partagé, le compte
  suivant lisait dans son menu et dans la palette les titres et références des fiches ouvertes par le précédent.
- **Limite** : les épinglés gardés sous l'ancienne clé commune sont perdus une fois ; les titres restent lisibles par qui
  ouvre le stockage du navigateur.
- **Vérifié** : `navMemory.test.js` (« poste partagé : le compte suivant ne lit rien… », listes communes effacées, rien
  d'écrit sans compte) et `Layout.palette.test.jsx` (« poste partagé : le menu du compte suivant ne montre aucune fiche
  du précédent ») : rouges sur l'ancien module, verts sur la branche.
- **Commit** : NAV-06, épinglés et récents par compte.
