# 2026-12-30 — Notes de travail : le demandeur responsable désigné par un autre (SOC-24)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le demandeur d'un enregistrement lit et écrit les notes de travail s'il en est responsable parce qu'un autre
  l'a désigné, en personne ou par son groupe ; l'historique dit qui a désigné. Le journal d'audit trace aussi un changement
  de compte responsable sous un même nom affiché.
- **Pourquoi** : préciser SOC-24 : la désignation vient de l'équipe qui traite. Conséquence : qui déclare un enregistrement puis s'en
  charge seul n'en tient pas les notes, sauf s'il est gestionnaire du périmètre.
- **Fichiers** : `CommentsController.cs` (`NotesAllowedAsync`), `AssistedDrafting.cs`, `AuditInterceptor.cs`, `AuditEntry.cs`,
  `CommentsTests.cs`.
- **Documentation** : SOC-24 dans `regles-metier.md`.
- **Vérifié** : un test dans `CommentsTests.cs`, cinq désignations successives d'un même incident.
- **Commit** : notes de travail du demandeur responsable, selon qui l'a désigné (SOC-24).
