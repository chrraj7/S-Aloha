# 2027-01-01 — Dossier hors ligne et état de la résilience : la CMDB lue une fois (#1014)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `Resilience.PlansAsync` calcule le plan de plusieurs services sur une seule lecture de la CMDB
  (`LoadSharedAsync`, déjà employé par la continuité et la préparation des services depuis #565), cycles regroupés au
  besoin. `OfflineKit.BuildAsync` (SCM-42) l'emploie au lieu de `Resilience.PlanAsync` service par service.
  `ResilienceEvidence.ComputeAsync` (CAR-19) lit une fois les CI retirés et les appuis de tous les services
  (`CmdbMap.UpstreamOfService`), puis plan et écarts par `Resilience.ContinuityAsync`, au lieu de
  `CmdbMap.UpstreamOfServiceAsync`, `Resilience.PlanAsync` et `Resilience.CoherenceAsync` pour chaque service.
- **Pourquoi** : #1014 — sur un périmètre de 40 services, la CMDB était relue 40 fois à la production du dossier
  hors ligne, et trois fois par service pour l'état de la résilience.
- **Fichiers** : `Resilience.cs`, `OfflineKit.cs`, `ResilienceEvidence.cs` ; deux tests, et le compteur de commandes
  SQL de `ResilienceTests` rendu accessible aux autres classes de tests.
- **Documentation** : cellules de statut de SCM-42 (`gestion-de-la-continuite-des-services.md`) et de CAR-19
  (`cartographie-et-resilience.md`).
- **Vérifié** : `ContinuityExercisesTests.SCM_42_le_dossier_hors_ligne_lit_la_CMDB_une_fois_pour_tous_les_services`
  et `ResilienceEvidenceTests.CAR_19_l_etat_de_la_resilience_lit_la_CMDB_une_fois_pour_tous_les_services` — vingt
  services de plus ne font pas vingt requêtes de plus, et plans et comptes restent justes. Rouges sur `main` 5f87b9b
  (dossier : 26 commandes SQL avant, 145 avec vingt services de plus ; état de la résilience : 60 avant, 340 après),
  verts avec le changement. Suite d'API complète : 748 verts, et les 10 échecs connus de `SshAgentTests` et
  `SnmpAgentTests` (conteneur de test sans réseau).
- **Commit** : correction de #1014.
