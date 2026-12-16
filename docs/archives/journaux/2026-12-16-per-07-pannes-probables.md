# 2026-12-16 — PER-07 : l'incident déplacé quitte la panne probable de son ancien périmètre

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : quand un incident change de périmètre (`PUT` avec un autre `perimeterId`), l'API le retire, avec ses
  enfants terminés qui le suivent (INC-16), des pannes probables ouvertes d'un autre périmètre (TRI-07), et ferme
  celles qui gardent moins de deux incidents ouverts, comme sur un signalement du conteneur. Le bloc « Urgent » de la
  console ne compte plus que les incidents d'une panne restés dans son périmètre.
- **Pourquoi** : TRI-11 (« une panne probable ne regroupe jamais deux périmètres ») ; l'API garde la panne même
  conteneur arrêté (TRI-07), elle doit donc la tenir à jour au déplacement sans attendre le conteneur.
- **Vérifié** : `ProbableOutagesTests.PER_07_TRI_11_l_incident_deplace_quitte_la_panne_de_son_ancien_perimetre_qui_se_ferme_sous_deux`,
  rouge avant la correction (déplacement, puis panne déjà incohérente en base lue par la console), vert après ;
  suite d'API complète.
- **Fichiers** : `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `backend/Core/Pilotage/ConsoleController.cs`, `tests/SAloha.Api.Tests/ProbableOutagesTests.cs`
- **Documentation** : périmètres (PER-07), tri assisté des tickets (TRI-11)
- **Commit** : PER-07, pannes probables d'un incident déplacé
