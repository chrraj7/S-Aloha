# 2026-12-17 — Configuration : un tiers ne se désigne plus propriétaire d'un CI (CFG-11)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `PUT /api/configuration-items/{id}` refuse (400) le changement de propriétaire d'un CI par un User
  qui n'est ni le propriétaire en place, ni membre du groupe propriétaire, ni gestionnaire du périmètre. Un CI
  sans propriétaire se voit désigner le sien librement. Référence de la configuration : § 2 (ligne « Changer le
  propriétaire »), champ `Owner…`, CFG-11 et son scénario.
- **Pourquoi** : la vérification (CFG-15) et le test de restauration (CAR-17) sont réservés au propriétaire,
  mais un User se désignait propriétaire d'un premier envoi puis les enregistrait au second (#722). Décision du
  mainteneur du 2026-12-16, option A, comme #269 pour les enregistrements engagés.
- **Vérifié** : `ConfigurationImpactTests.CFG_11_CFG_15_CAR_17_un_tiers_ne_se_designe_pas_proprietaire_d_un_CI_pour_le_verifier`,
  rouge avant la correction (200 au lieu de 400), vert après ; suite d'API complète ; `python3 scripts/check-docs.py`
  sans erreur.
- **Commit** : correction de #722.
