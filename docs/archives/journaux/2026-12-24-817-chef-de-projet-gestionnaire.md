# 2026-12-24 — Projets : le chef de projet ne valide pas le sien, même gestionnaire (#817)

- **Quoi** : `ProjectsController` refuse (403, avec son motif) le passage Cadrage → En cours à qui pilote le projet,
  gestionnaire et Admin compris, y compris quand la même requête désigne un autre chef de projet. Le refus passe par un
  point d'extension de `RecordController`, `DecisionRefusal`, sans effet sur les autres pratiques. § 2, table des
  transitions, PRJ-08 et son scénario d'acceptation précisés dans `gestion-de-projet.md`. Le chargeur de démonstration
  fait valider par l'Admin le projet Kanban que Marc Manager pilote.
- **Pourquoi** : audit du 2026-12-23 (#817). La spécification excluait le chef de projet au § 2 et admettait la colonne
  Manager ; le code ne regardait que le rôle, si bien qu'un gestionnaire devenu chef de son projet (PRJ-01) le validait
  seul. Décision du mainteneur du 2026-12-24 sur #817 : option A, « sur un projet, on est soit chef de projet, soit
  gestionnaire » ; un autre gestionnaire du même périmètre valide, l'Admin quand il n'y en a pas d'autre.
- **Limite** : l'API ne sait pas si le périmètre a un autre gestionnaire (les rôles viennent de l'annuaire) ; l'Admin
  qui ne pilote pas le projet peut donc toujours le valider.
- **Vérifié** : test `PRJ_08_le_chef_de_projet_gestionnaire_ne_valide_pas_son_projet`, vert dans la CI avec la
  correction. Sur `main`, l'audit avait obtenu 200 là où le test attend 403 (#817) ; le test lui-même n'a pas été
  lancé sur `main` hors du contrôle « Preuve » de la PR.
- **Commit** : correction de #817.
