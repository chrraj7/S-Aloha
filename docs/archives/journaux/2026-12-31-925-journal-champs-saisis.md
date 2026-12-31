# 2026-12-31 — Journal d'audit : les dates saisies et le type de responsable sont tracés (#925, SOC-20)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `AuditInterceptor.Changes` n'écarte plus les champs par leur suffixe (`…At`, `…By`, `…Id`), mais par une
  liste explicite (`Untraced`) : `Reference`, `DataJson`, création et mise à jour (date et auteur), échéances
  calculées (`ResolutionDueAt`, `ResponseDueAt`, `EarlyWarningDueAt`, `NotificationDueAt`, `FinalReportDueAt`),
  horodatages et auteurs posés par une transition ou un geste dédié (`ResolvedAt`, `ClosedAt`, `ApprovedBy`,
  `PublishedAt`, `LastVerifiedAt`…), identifiants doublés d'un libellé déjà tracé (`ServiceId`, `OwnerId`, `CallerId`,
  `BusinessOwnerId`, `TechnicalOwnerId`, `ChangeId`, `PrincipalId`) et le problème parent d'une action ou d'une
  analyse. Tout autre champ se trace avec l'ancienne et la nouvelle valeur : `OccurredAt`, `AwareAt`,
  `EarlyWarningSentAt`, `NotificationSentAt`, `FinalReportSentAt`, `StartedAt` d'un exercice, `OwnerType`, `ParentId`,
  `IncidentId`, `StandardModelId`, `CatalogItemId`, `ProcedureArticleId`. Le changement de responsable sous le même nom
  affiché reste tracé par son compte, comme avant.
- **Pourquoi** : décision du mainteneur du 2026-12-31 sur #925 (option A) : SOC-20 trace toute modification, et les
  suffixes emportaient des données saisies (déplacer la prise de connaissance d'une déclaration déplace ses
  échéances de 24 h et de 72 h sans trace de l'ancienne date). Les dates saisies sont celles des DTO ; les autres
  `…At` ne sont posés que par l'API.
- **Fichiers** : `backend/Core/Audit/AuditInterceptor.cs`, `tests/Tafarina.Api.Tests/AuditTests.cs`.
- **Documentation** : SOC-20 (`docs/reference/regles-metier.md`, cellule de statut).
- **Vérifié** : `AuditTests.SOC_20_les_dates_saisies_et_le_type_de_responsable_sont_traces` (début d'un incident
  avancé de 5 h, responsable passé d'un utilisateur à un groupe, prise de connaissance d'une déclaration avancée de
  29 h ; témoins : création, mise à jour et échéances recalculées absentes du journal) échoue sur `main` et passe
  avec la correction. Suite d'API complète : aucun test d'historique à adapter.
- **Reste** : la partie 2 de #925, les projets (`project`) et les réponses d'une évaluation, tracées sur l'évaluation.
- **Commit** : correction de #925 (partie 1).
