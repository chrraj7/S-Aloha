# 2026-12-18 — Connaissances : un tiers ne se désigne plus responsable d'un article (KB-03)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `PUT /api/knowledge/{id}` refuse (400) le changement de responsable d'un article par un User qui
  n'est ni le responsable en place, ni membre du groupe responsable, ni gestionnaire du périmètre. Un article
  sans responsable se voit désigner le sien librement. Référence des connaissances : § 2 (ligne « Changer le
  responsable »), KB-03 et son scénario, § 9 (`PUT`).
- **Pourquoi** : la revue (confirmer, demander l'archivage, KB-17) est réservée au responsable, mais un User se
  désignait responsable d'un premier envoi, puis confirmait la revue au second, ce qui effaçait aussi la demande
  d'archivage du responsable (#730). Décision du mainteneur du 2026-12-17, option A, comme #722 pour les CI.
- **Vérifié** : `KnowledgeTests.KB_03_un_tiers_ne_se_designe_pas_responsable_pour_faire_la_revue`, rouge avant
  la correction (200 au lieu de 400), vert après ; suite d'API complète ; `python3 scripts/check-docs.py` sans
  erreur.
- **Commit** : correction de #730.
