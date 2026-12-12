# 2026-12-12 — Fiches : bandeaux avec un ton, suppressions en rouge, listes dans leur cadre

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. un avis sans ton (`.notice` seule) prend celui d'une information ; le bandeau « Panne
     probable » est rouge tant que l'incident parent n'est pas majeur, ambre ensuite, et ses
     statuts passent par `StatusBadge` ; les avis des fonctionnalités optionnelles, du modèle de
     langage, des jetons d'accès et du reporting déclarent leur ton ;
  2. les suppressions et retraits d'une rangée d'actions sont en contour rouge (`btn ghost
     danger`) : analyse et action d'un problème, lien, relation de CI, affectation d'un
     périmètre, commentaire, objet d'un projet ;
  3. une liste de contenu (sans classe, ou `.small`) garde un retrait de 20 px.
- **Pourquoi** : audit de design du 2026-12-11 (A10, A11, A13). L'encadré le plus urgent de
  l'application était le seul sans couleur d'alerte, cadre d'un pixel et statuts en gras nu ;
  « Supprimer » avait le contour bleu de « Créer un changement » ; la remise à zéro générale des
  marges laissait les puces hors de leur bloc.
- **Vérifié** sur le laboratoire : bandeau au ton ambre avec ses quatre statuts en badges ;
  suppressions en rouge sur trois onglets d'un problème ; sur dix pages, aucune liste à puces
  sans retrait, aucune liste sans puce qui en ait pris un (la console en prenait un au premier
  essai : la règle est limitée aux listes de contenu).
- **Non fait** : pas de confirmation ajoutée aux retraits réversibles (lien, relation,
  affectation), qui se refont d'un geste.
