# 2026-12-11 — Démonstration : les deux piliers chargés

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le chargeur de la démonstration (`demo/donnees/charger.py`) charge aussi, par l'API,
  ce que le README met en avant :
  - **résilience** (CAR) : cibles RTO et RPO de la Messagerie, de l'ERP Finances et de l'Accès
    distant ; deux CI de type Données (Boîtes aux lettres, Comptabilité générale) et leurs relations
    (Possède, Dépend de) ; neuf fiches de reconstruction (durée, site de secours, automatisation,
    confiance, procédure pour trois) ; quatre tests de restauration, dont un échoué et un de plus de
    12 mois ;
  - **NIS 2** : une auto-évaluation « Entité essentielle » en cours, renseignée aux trois cinquièmes
    (91 exigences sur 152) ;
  - un **incident de sécurité** (INC-40 : compte de messagerie compromis, hameçonnage) et sa
    **déclaration réglementaire** à l'ANSSI, « À déclarer », dont l'alerte précoce est due sous 24 h ;
  - deux **projets** : Scrum (un sprint et ses user stories), Kanban.
- **Pourquoi** : revue du produit de bout en bout du même jour ; sur une pile neuve, la démonstration
  n'avait ni évaluation NIS 2, ni projet, ni déclaration, et la page Résilience n'y montrait que des
  manques, alors que le README présente la cartographie et la résilience comme le pilier NIS 2. Les
  captures venaient d'un script de données hors dépôt.
- **Vérifié** : pile de démonstration neuve (images `edge`) avec le chargeur modifié, chargement sans
  erreur ; recette (`scripts/recette.py --fonctionnalites --mcp`) sans écart ; pages Résilience,
  évaluation, déclaration et projets relues dans l'interface.
- **Documentation** : `docs/reference/exploitation.md` (mode démonstration), `README.md`
- **Commit** : Démonstration, les deux piliers chargés
