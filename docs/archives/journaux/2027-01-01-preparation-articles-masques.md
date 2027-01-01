# 2027-01-01 — Continuité : articles de la préparation masqués hors périmètre (SCM-41, PER-08)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/ServiceContinuityManagement/PreparationStates.cs` : `ReadAsync` reçoit la portée du lecteur ; un article relié qui n'est plus Publié et dont le lecteur ne voit pas le périmètre est rendu masqué (`hidden`, sans identifiant, référence ni titre), et compte toujours pour « À revoir ». La page (`GET` et `PUT /api/continuity/preparation`) et le kit hors ligne (`OfflineKit.cs`) passent la portée ; le taux et les relances, qui ne nomment aucun article, ne changent pas.
  - `frontend/src/modules/service-continuity-management/pages/Preparation.jsx` : un article masqué s'affiche sans lien et ne part pas dans le formulaire (un article non Publié y serait refusé).
- **Pourquoi** : un article Publié se lit de toute l'organisation (PER-05) ; archivé ou repassé en revue, il ne l'est plus, et un périmètre qui suit l'état de l'organisation ne doit pas en lire la référence ni le titre (PER-08).
- **Vérifié** : `PreparationPointsTests.SCM_41_un_article_archive_d_un_autre_perimetre_est_masque_au_perimetre_qui_suit_l_organisation`, rouge sur `main` (titre lu par le périmètre qui suit), vert sur la branche ; `Preparation.test.jsx` (article masqué sans lien, absent du formulaire), rouge sur l'ancien composant ; suite d'API, `npx vitest run`, `npx vite build`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`.
- **Commit** : articles de la préparation masqués hors périmètre (SCM-41, PER-08).
