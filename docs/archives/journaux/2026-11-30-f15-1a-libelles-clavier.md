# 2026-11-30 — F15 étape 1a : libellés reliés à leurs champs, fichier au clavier

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 1a du chantier F15 (#449). Les 75 libellés orphelins de l'interface
  (`<label>` sans contrôle désigné, seize fichiers) sont reliés à leur champ par `htmlFor` et un
  identifiant tiré de `useId`, ou deviennent le titre d'un groupe de contrôles
  (`.field-label`) ; `RecordForm` ajoute `aria-required` et relie l'aide par
  `aria-describedby` ; `DirectoryPicker`, `CategoryInput` et `ServiceSelect` reçoivent
  l'identifiant du libellé. « Joindre un fichier » et « Importer oui.csv » deviennent de vrais
  boutons qui ouvrent le champ fichier caché. Les boutons « × » disent ce qu'ils retirent ; le
  champ de liaison par référence a un libellé.
- **Pourquoi** : constats 44 (haute), 45 (moyenne) et 46 (haute) de
  l'[audit du contenu des pages](../audit-contenus-2026-11-30.md) : aucun champ de création ni
  de fiche n'avait de nom accessible, et un fichier ne pouvait pas être joint au clavier.
- **Preuve** : `Accessibilite.test.jsx` (aucun libellé orphelin dans le code, champ du
  formulaire commun nommé avec son obligation et son aide, bouton de pièce jointe focalisable
  qui ouvre le sélecteur, noms accessibles des boutons de retrait) ; suite Vitest complète
  (276 tests) et construction de l'interface vertes.
- **Fichiers** : `frontend/src/core/components/RecordForm.jsx`, `Attachments.jsx`,
  `LinkedItems.jsx`, `Comments.jsx`, `DirectoryPicker.jsx`, `CategoryInput.jsx`,
  `ServiceSelect.jsx`, et les formulaires des problèmes, de la découverte, des périmètres, des
  incidents, des articles, du catalogue de demandes et du sas
- **Documentation** : `docs/reference/frontend.md` (§ Design, Accessibilité), plan d'action
  (étape 1a)
- **Commit** : F15 étape 1a
