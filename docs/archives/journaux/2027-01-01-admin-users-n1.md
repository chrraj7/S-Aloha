# 2027-01-01 — Administration › Utilisateurs : supprimer la requête SQL par compte AD (#991)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Perimeters/PerimeterAccess.cs` : ajout de la fonction pure `RolesFromAssignments` réutilisée par `RolesAsync`.
  - `backend/Core/Administration/AdminController.cs` : `GET /api/admin/users` appelle `RolesFromAssignments` sur `assignments` déjà chargé en mémoire au lieu d'exécuter `RolesAsync(db, ...)` dans la boucle `foreach (var m in members)`.
  - `tests/Tafarina.Api.Tests/AdminUsersTests.cs` : `ADM_10_RolesFromAssignments_reproduit_les_roles_effectifs_en_memoire` (mêmes rôles) et `ADM_10_le_nombre_de_requetes_ne_depend_pas_du_nombre_de_comptes` (autant de lectures pour 2 comptes que pour 40).
- **Pourquoi** : éviter N requêtes SQL redondantes à l'ouverture d'Administration › Utilisateurs sur les annuaires volumineux — issue #991.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : calcul en mémoire des rôles effectifs dans `GET /api/admin/users` (#991).
