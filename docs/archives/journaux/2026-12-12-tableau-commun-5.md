# 2026-12-12 — Tableau commun, dernier lot

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : vingt tableaux de plus passent par `DataTable` : actions correctives, sas de
  staging (actifs, relations proposées), CMDB assistée (analyses, propositions), découverte du
  réseau (six tableaux), réglages NIS 2 (deux), appels du modèle de langage, exigences d'une
  comparaison, fiche d'un actif du sas (logiciels, comparaison avec la CMDB), burndown, données
  d'un graphique, décomptes d'un périmètre, relations d'un CI. Le composant gagne `head` (un
  contenu d'en-tête, pour la case « tout sélectionner ») et `headless` (en-têtes réservés aux
  lecteurs d'écran, pour une liste qui se lit seule).
- **Pourquoi** : fin de la migration demandée par le mainteneur (audit de design du 2026-12-11,
  A22). Sur 61 tableaux écrits à la main, 58 passent par le composant.
- **Restent écrits à la main** : le questionnaire d'une évaluation, les scores d'une comparaison
  et les catégories — chaque ligne y est un composant qui porte son propre état de saisie.
- **Vérifié** : suite de tests de l'interface ; sur le laboratoire, vingt-huit vues à 1 440 et
  390 px sans erreur de page ni tableau plus large que l'écran. Le sas de staging, les fins de
  support et les clés retenues n'y avaient pas de données : non vus remplis.
