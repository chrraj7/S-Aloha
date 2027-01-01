# 2027-01-01 — Preuve de la découverte : une identité d'agent en attente d'accord n'est pas comptée (NIS-25)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'état de la découverte joint en preuve (`DiscoveryEvidence.ComputeAsync`) ne compte plus, dans sa
  ligne « Agents d'inventaire », les identités en attente d'accord (`DiscoveryAgents.PendingSince`) : ni parmi les
  actifs, ni parmi les silencieux depuis plus de 30 jours.
- **Pourquoi** : depuis CFG-59, un enrôlement sous un nom déjà connu du périmètre attend l'accord d'un gestionnaire
  et ses rapports sont différés ; tant qu'il attend, ce n'est pas un agent du parc, et la preuve le comptait comme
  actif, puis comme silencieux passé 30 jours.
- **Fichiers** : `backend/Modules/ComplianceAssessment/DiscoveryEvidence.cs`,
  `tests/Tafarina.Api.Tests/DiscoveryEvidenceTests.cs`.
- **Documentation** : `docs/reference/processus/conformite-nis2.md` (cellule de statut de NIS-25).
- **Vérifié** : `NIS_25_une_identite_en_attente_d_accord_n_est_pas_comptee_parmi_les_agents` (un poste actif, deux
  identités en attente sous le nom d'un CI, dont une depuis plus de 30 jours : « 1 actif(s), 0 silencieux ») échoue
  sans la correction et passe avec elle.
- **Commit** : NIS-25, identités en attente hors de la preuve de la découverte.
