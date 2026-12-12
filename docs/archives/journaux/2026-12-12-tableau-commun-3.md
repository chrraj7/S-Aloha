# 2026-12-12 — Tableau commun, troisième lot

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : six tableaux de plus passent par `DataTable` : la carte de la CMDB en tableau, le
  catalogue de demandes, les tâches d'une demande, les accords d'un service, les tests de
  restauration d'un CI, les affectations d'un périmètre (dont le bouton de retrait reçoit un
  nom lu par les lecteurs d'écran).
- **Pourquoi** : suite de la migration demandée par le mainteneur (audit de design du
  2026-12-11, constat A22). Au-dessus de 640 px, rien ne change ; sur téléphone, ces tableaux
  prennent la carte par ligne.
- **Vérifié** : suite de tests de l'interface, dont la carte en tableau (en-têtes et place des
  cellules). Sur le laboratoire, aucune erreur de page sur les fiches et pages concernées à
  1 440 et 390 px ; les enregistrements ouverts n'y portaient pas de données pour ces tableaux,
  qui n'ont donc pas été vus remplis.
- **Reste** : les tableaux à structure propre — découverte du réseau, sas de staging,
  comparaisons, questionnaire, console, catégories, réglages NIS 2, listes sans en-tête.
