# 2026-12-14 — PER-07 : les propositions suivent l'enregistrement déplacé

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : quand un enregistrement change de périmètre (`PUT` avec un autre `perimeterId`), ses propositions de
  fonctionnalité optionnelle (OPT-14 : CMDB assistée, tri assisté, rédaction assistée) prennent le nouveau
  périmètre, comme ses notifications (SOC-23) ; celles d'un incident enfant terminé qui suit son parent (INC-16)
  aussi. La file de la CMDB assistée et les compteurs de la console, qui
  filtrent sur ce périmètre, montrent alors la proposition au gestionnaire du nouveau périmètre.
- **Pourquoi** : le périmètre est copié dans la proposition à son dépôt ; il ne suivait pas le déplacement.
- **Vérifié** : `AssistedCmdbProposalsTests.PER_07_les_propositions_suivent_le_CI_deplace_dans_la_file_du_nouveau_perimetre_seulement`
  et `PerimeterRightsTests.PER_07_INC_16_un_enfant_termine_suit_le_parent_deplace_un_enfant_ouvert_le_retient`
  (propositions du parent et de l'enfant), rouges avant la correction, verts après ; suite d'API complète.
- **Fichiers** : `backend/Core/Records/RecordController.cs`,
  `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/AssistedCmdbProposalsTests.cs`, `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation** : périmètres (PER-07)
- **Commit** : PER-07, propositions d'un enregistrement déplacé
