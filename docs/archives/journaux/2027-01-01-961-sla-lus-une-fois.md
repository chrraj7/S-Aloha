# 2027-01-01 — Rattrapage des échéances SLA : SLA lus une fois (#961, troisième point)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `IncidentSla.BackfillAsync` (INC-21, SLM-13) lit en trois requêtes le fuseau de l'organisation, les SLA
  En vigueur et les services qu'ils couvrent, puis calcule en mémoire l'échéance de résolution et de prise en charge
  de chaque incident repris. Le calcul lui-même (`IncidentSla.Deadline`, nouveau) est celui de
  `DueAsync` et `ResponseDueAsync`, qui l'appellent aussi : SLA valides le jour de la déclaration dans le fuseau de
  l'organisation (SLM-04), plus court délai de la priorité, heures de service du service (SLM-14), temps En attente
  ajouté (INC-22).
- **Pourquoi** : #961, troisième point de la correction suggérée — chaque échéance relisait le fuseau, les SLA du
  service et le service, deux échéances par incident. Les deux premiers points sont corrigés par #1036.
- **Fichiers** : `IncidentSla.cs`, un test (`SlaBackfillTests.cs`).
- **Documentation** : `exploitation.md` (rattrapage après le démarrage).
- **Vérifié** : `SlaBackfillTests.INC_21_le_rattrapage_lit_les_SLA_une_fois_pour_tous_les_incidents` — rouge sur
  `main` c5791f8 (13 commandes SQL pour un incident, 173 pour vingt et un), vert avec le changement ; les échéances
  recalculées sont celles posées à la déclaration. Tests des incidents et des niveaux de service : 65 verts. Suite d'API complète : 752 verts, et les 10 échecs connus de `SshAgentTests` et `SnmpAgentTests` (conteneur de test sans réseau).
- **Commit** : correction de #961.
