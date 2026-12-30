# 2026-12-30 — Historique et conflits de calendrier : l'enregistrement d'un autre périmètre n'est pas nommé (PER-08)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans `GET /api/audit`, une ligne « Lien ajouté » ou « Lien retiré » (lien inter-processus ou relation de
  CI) dont l'autre extrémité est d'un périmètre que l'utilisateur ne voit pas cite « Enregistrement d'un autre
  périmètre » à la place de sa référence ; l'Admin lit les références. Le refus d'autoriser un changement en conflit
  de calendrier (CHG-22) cite « un changement d'un autre périmètre » à la place de sa référence, comme
  `GET /api/changes/{id}/conflicts`. La chronologie que la rédaction assistée lit aux droits du demandeur (RED-05,
  `…/records/{type}/{recordId}/history` du port interne) masque de même.
- **Pourquoi** : PER-08 — un lien ne donne pas accès à l'enregistrement d'un autre périmètre ; la liste des liens et la
  route des conflits le masquaient déjà, l'historique et le message de refus le nommaient encore.
- **Fichiers** : `AuditController.cs`, `ChangesController.cs`, `AssistedDrafting.cs`, les tests.
- **Documentation** : SOC-20 (`regles-metier.md`) et CHG-22 (`habilitation-des-changements.md`).
- **Vérifié** : `PerimeterHistoryTests` — l'historique d'un CI du Siège relié à un CI du Siège (témoin, nommé) et à un
  CI de l'Usine, lié puis délié d'un incident de l'Usine : trois lignes masquées pour un User du Siège, aucune
  référence de l'Usine dans la réponse, l'Admin les lit ; un changement du Siège en conflit avec un changement du Siège
  (témoin, cité) et un de l'Usine : le refus ne cite pas celui de l'Usine ; dans
  `AssistedDraftingTests.RED_03_revue_par_qui_peut_modifier_le_probleme_sans_l_enfant_d_un_autre_perimetre`, la
  chronologie du majeur lue pour un gestionnaire du Siège ne nomme pas l'incident d'Usine qui lui est lié. Rouges sur `main`, verts avec le changement.
  Une référence qui ne désigne plus aucun enregistrement reste telle quelle.
- **Commit** : historique et refus CHG-22 sans référence d'un autre périmètre (PER-08).
