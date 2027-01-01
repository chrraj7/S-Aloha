# 2027-01-01 — Journal d'audit : les projets et les réponses d'une évaluation sont tracés (#925, SOC-20)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `AuditInterceptor.TypeOf` connaît les projets (`project`) : création, champs modifiés, transitions et
  suppression d'un projet se tracent comme pour les autres enregistrements, et l'onglet « Historique » de sa fiche,
  déjà présent, n'est plus vide. Les réponses d'une évaluation (`AssessmentResponse`) se tracent sur l'évaluation,
  champ « réponse <code> · score », « · notApplicable », « · justification », comme les actions d'un problème sur le
  problème ; la première réponse à une exigence crée sa ligne en base, ses valeurs se tracent donc depuis « vide »,
  pour que l'historique dise le premier score. `UpdatedAt` et `UpdatedBy` de la réponse restent écartés (liste
  `Untraced`).
- **Pourquoi** : partie 2 de la décision du mainteneur du 2026-12-31 sur #925 (option A) : « `TypeOf` couvre les
  projets (`project`), et les réponses d'une évaluation se tracent sur l'évaluation ». La partie 1 (champs écartés
  nommés un à un) est sur `main` depuis #982.
- **Fichiers** : `backend/Core/Audit/AuditInterceptor.cs`, `tests/Tafarina.Api.Tests/AuditTests.cs`.
- **Documentation** : SOC-20 (`docs/reference/regles-metier.md`, cellule de statut : le reliquat 🔜 est soldé).
- **Vérifié** : `AuditTests.SOC_20_projets_et_reponses_d_une_evaluation_sont_traces` (projet créé puis renommé ;
  réponse à une exigence notée 1 puis 3, justification changée ; témoin : ni `updatedAt` ni `updatedBy` au journal)
  échoue sur `main` et passe avec la correction.
- **Commit** : correction de #925 (partie 2).
