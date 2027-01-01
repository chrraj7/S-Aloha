# 2027-01-01 — Interface : boutons en attente pendant une demande, suppression de catégorie confirmée (#1018)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : pendant la demande, le bouton qui l'a lancée attend (`disabled`), et le formulaire ne renvoie rien :
  « Enregistrer le test » de la fiche de reconstruction (`Reconstruction.jsx`), l'ajout, le renommage, la
  (dés)activation et la suppression d'une catégorie (`Categories.jsx`), « Envoyer » de l'avis de satisfaction
  (`Satisfaction`, `RequestDetail.jsx`). La suppression d'une catégorie passe d'abord par `confirmAction`.
- **Pourquoi** : #1018, points 1 et 2 — un double-clic enregistrait un test de restauration en double, affichait
  « existe déjà » pour une catégorie qui venait d'être créée, et envoyait l'avis deux fois ; une catégorie se
  supprimait sans confirmation. Le point 3 (relecture de la CMDB assistée onglet caché) reste à faire, dans une PR à
  part.
- **Fichiers** : `Categories.jsx`, `Reconstruction.jsx`, `RequestDetail.jsx`, leurs tests.
- **Documentation** : `frontend.md`, ligne des catégories.
- **Vérifié** : `Reconstruction.test.jsx`, `RequestTasks.test.jsx`, `Categories.test.jsx` — un double-clic n'envoie
  qu'une demande ; la suppression d'une catégorie attend la confirmation, « Annuler » ne supprime rien. Rouges sur
  `main` f0e7f35 (deux demandes, aucune confirmation), verts avec le changement. Suite de l'interface : 791 tests
  verts ; `vite build` sans erreur.
- **Commit** : correction de #1018 (points 1 et 2).
