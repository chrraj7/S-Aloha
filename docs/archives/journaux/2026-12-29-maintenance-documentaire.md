# 2026-12-29 — Maintenance documentaire hebdomadaire

<sub>[← Archives](../readme.md)</sub>

Passe de la semaine, partie de la relève du lundi (première passe de la semaine du 28). Zone vérifiée : semaine 5 du mois, README, produit, glossaire et CHANGELOG. Dernier passage de la routine : 2026-12-28, soit un seul commit de code sur `main` depuis (SCM-30, les preuves au poste de pilotage de la capacité de reconstruction, #890), documenté dans sa propre PR (référence, plan, journal, note du journal des versions).

## README, produit, glossaire et CHANGELOG relus

- **Quoi** : aucune correction. Les badges du README concordent (.NET 11 : `net11.0` dans `backend/Tafarina.Api.csproj` ; React 19 : `react ^19.3.1` dans `frontend/package.json` ; PostgreSQL 16 : `pgvector/pgvector:0.8.7-pg16` dans `docker-compose.yml:6`). Aucune page d'entrée n'annonce plus « la première version stable » ; la recherche des numéros d'édition d'ITIL ne sort rien ; aucun lien ne pointe vers l'ancien nom du compte du mainteneur ; la section « Non publié » du CHANGELOG est vide, la note de #890 attend le versement du lundi.
- **Pourquoi** : contrôle tournant de la semaine 5.
- **Fichiers** : aucun.
- **Documentation** : aucune.
- **Commit** : contrôle de la semaine 5.

## Application mobile

- **Quoi** : le plan d'action ajoute, à la ligne du mobile, le nom de Tafarina pris par l'application le 2026-12-28 (Tafarina Mobile #64) et l'en-tête `X-Tafarina` (#67). Aucune fonction ajoutée ni retirée : `README.md` § Application mobile et `produit.md` restent justes.
- **Pourquoi** : relecture hebdomadaire du dépôt mobile (`git log --since="8 days ago"`).
- **Fichiers** : `docs/plan-action.md`.
- **Documentation** : le plan d'action.
- **Commit** : relecture du mobile de la semaine.

## Plan d'action recalé sur les issues

- **Quoi** : aucun passage à corriger. Les trois issues ouvertes (#502, #503, #531) sont présentées comme ouvertes ; aucune issue fermée n'est présentée comme ouverte ; aucune clôture nouvelle depuis le 2026-12-21. Le bloc « Prochaine séance » n'a pas changé : sa date reste celle de sa dernière mise à jour.
- **Pourquoi** : décision du 2026-11-04, le plan est recalé sur l'état des issues à chaque passe.
- **Fichiers** : aucun.
- **Documentation** : aucune.
- **Commit** : recalage de la semaine.
- **Issues citées par le plan** : 120 numéros relus (numéros cités sous la forme `#N` ou `issues/N`, pull requests comprises). Ouvertes : #502, #503, #531. Toutes les autres sont fermées, la dernière le 2026-12-21 (PR #759).
