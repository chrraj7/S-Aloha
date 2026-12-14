# 2026-12-14 — Maintenance documentaire hebdomadaire

<sub>[← Archives](../readme.md)</sub>

Passe du lundi. Zone vérifiée : semaine 2 du mois, architecture, base de données et API contre `backend/`. Dernier passage de la routine : 2026-12-08, soit 50 commits sur `main` depuis (dont l'application mobile, la dette de style, le site et les listes).

## Plan d'action recalé sur les issues

- **Quoi** : le plan présentait comme restantes ou ouvertes des issues fermées depuis. Corrigé : [#478](https://github.com/chrraj7/S-Aloha/issues/478) fermée le 2026-12-09 par #533 (libellés NIS 2, 6, 62, 77, qui passent de « reste » à « traités ») ; [#527](https://github.com/chrraj7/S-Aloha/issues/527) à [#530](https://github.com/chrraj7/S-Aloha/issues/530) fermées le 2026-12-12 par #596, #579 (#528 et #529) et #595 ; la pull request #519 (Q5, `dotnet format`), fusionnée le 2026-12-12, ne figure plus parmi les restes (Q5 est soldé au tableau des questions) ; [#504](https://github.com/chrraj7/S-Aloha/issues/504) fermée le 2026-12-11 par le mainteneur, sans pull request liée : le plan le dit, et le défaut (`Assert.Empty` sur une séquence filtrée) se retrouve encore dans `tests/SAloha.Features.Tests/CmdbCalibrationTests.cs:78`, à trancher par le mainteneur.
- **Pourquoi** : décision du 2026-11-04, le plan est recalé sur l'état des issues à chaque passe.
- **Fichiers** : `docs/plan-action.md`.
- **Documentation** : le plan d'action seul ; le bloc « Prochaine séance » est déjà daté du 2026-12-14 (#704).
- **Commit** : #478, #504, #519, #527 à #530.
- **Issues citées par le plan** : 113 numéros relus. Ouvertes : #502, #503, #531. Fermées, par date de clôture :
  - 2026-10-06 : PR #2, #4, #5, #8, #9, #11, #12, #13, #16, #17, #18, #19, #20, #31, #33, #34 ; 2026-10-07 : #26, PR #42 ; 2026-10-08 : PR #47, #48, #50, #51, #52 ; 2026-10-10 : PR #53, #54 ; 2026-10-12 : #25
  - 2026-10-23 : #124, PR #172 ; 2026-10-26 : #120 ; 2026-11-03 : #121, #122, #123, #125 ; 2026-11-10 : PR #289
  - 2026-11-23 : #363, #364, PR #377, #391 ; 2026-11-24 : #126, #280, #362, #365 à #368, #426, PR #399, #404, #406, #407, #411, #415, #418, #419, #421, #422, #423, #434
  - 2026-11-30 : #449, PR #446, #456, #457, #458 ; 2026-12-01 : #448, #455, PR #469, #471
  - 2026-12-05 : #472 à #477, #479 à #482, #485, PR #487 à #497, #499, #507, #509 ; 2026-12-07 : PR #508, #510, #515, #523, #524, #525
  - 2026-12-09 : #478, PR #533, #544, #550 ; 2026-12-10 : PR #554 ; 2026-12-11 : #504, PR #569, #570 ; 2026-12-12 : #527, #530, PR #519, #571

## Architecture et base de données relues contre le code

- **Quoi** : `architecture.md` § 3 ne montrait pas cinq dossiers du socle présents dans `backend/Core/` : `Administration`, `Attachments`, `Observability`, `Platform`, `Search` (ajoutés avec leurs fichiers principaux). `base-de-donnees.md` ne décrivait pas quatre migrations : `PersonalTokens` (table des jetons d'accès du serveur MCP), `NisConfigurableReferential` (colonnes `Level` et `Retired` des exigences, table `ReferentialStates`), `InventoryAgents` (`Perimeters.AgentIntervalHours`, tables `AgentEnrollmentTokens` et `DiscoveryAgents`), `AssessmentEvidenceContent` (colonne `AssessmentEvidences.Content`) ; les lignes sont ajoutées dans l'ordre des migrations.
- **Pourquoi** : contrôle tournant de la semaine 2 : chaque `[Route]` des contrôleurs (73 modèles) et chaque `DbSet` (57) cherchés dans la documentation.
- **Fichiers** : `docs/reference/architecture.md`, `docs/reference/base-de-donnees.md`.
- **Documentation** : les deux pages ; les dix routes des fonctionnalités assistées absentes du résumé de l'API (`/api/assisted-cmdb/*`, `/api/assisted-drafting`, leurs mesures et leurs routes internes) sont décrites dans `cmdb-assistee.md` et `redaction-assistee.md`, le résumé n'est pas modifié.
- **Commit** : contrôle de la semaine 2.
