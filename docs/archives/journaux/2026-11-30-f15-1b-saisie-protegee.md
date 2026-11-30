# 2026-11-30 — F15 étape 1b : saisie protégée, ce qui presse au-dessus du formulaire

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 1b du chantier F15 (#449). Le formulaire d'une fiche (`RecordDetail`) n'est
  plus recréé à chaque rechargement mais seulement en changeant d'enregistrement ; les champs
  modifiés gardent la valeur saisie, les autres suivent l'enregistrement rechargé ; il reste
  monté sur les autres onglets. Une garde (`core/unsavedGuard.js`) demande confirmation avant de
  quitter une fiche modifiée : lien de l'application, palette « Aller à », déconnexion,
  fermeture ou rechargement de l'onglet. Nouveau rendu `urgent` au-dessus du formulaire : panne
  probable, suggestions du tri et déclarations réglementaires (incident), propositions de la CMDB
  assistée (CI), échéances légales et rubriques (déclaration).
- **Pourquoi** : constats 39, 40, 49 (haute), 55, 57 (moyenne) et 64 (haute) de
  l'[audit du contenu des pages](../audit-contenus-2026-11-30.md) : appliquer une suggestion
  ou enregistrer les attributs d'un CI effaçait la saisie sans avertir, et l'urgent venait sous
  le formulaire.
- **Preuve** : `RecordDetail.saisie.test.jsx` (saisie gardée au rechargement par un encadré et
  au changement d'onglet, encadré urgent avant le formulaire, confirmation avant de quitter puis
  plus après l'enregistrement) ; suite Vitest complète verte.
- **Fichiers** : `frontend/src/core/components/RecordDetail.jsx`,
  `frontend/src/core/unsavedGuard.js`, `CommandPalette.jsx`, `Layout.jsx`, fiches incident, CI
  et déclaration
- **Documentation** : `docs/reference/frontend.md` (§ Onglets communs des fiches), plan
  d'action (étape 1b)
- **Commit** : F15 étape 1b
