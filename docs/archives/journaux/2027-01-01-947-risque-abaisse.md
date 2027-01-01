# 2027-01-01 — Changements : abaisser un risque Élevé ne contourne plus le CAB (CHG-20, #947)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/ChangeEnablement/Controllers/ChangesController.cs` : `CheckStatusAsync` refuse (400) l'autorisation dans l'envoi même qui abaisse un risque Élevé, et l'autorisation par la personne qui a fait la dernière baisse d'un risque Élevé (journal des changements de champ, `risk`) ; `StatusAfterManagerEditAsync` renvoie à Évalué, au lieu de le réautoriser au nom du gestionnaire (CHG-07), un changement autorisé dont il abaisse le risque Élevé ou dont il l'a abaissé.
  - `tests/Tafarina.Api.Tests/ChangeGovernanceTests.cs` : `CHG_20_abaisser_un_risque_eleve_ne_contourne_pas_le_CAB`, rouge sur `main` (200 au lieu de 400).
  - `tests/Tafarina.Api.Tests/ItilModulesTests.cs` : `F10_…` affirmait l'ancien comportement (un gestionnaire passe le risque de Élevé à Faible et autorise d'un même envoi) ; il suit désormais la décision.
  - `docs/reference/processus/habilitation-des-changements.md` : énoncé de CHG-20 tel que la décision l'écrit, cellule de statut et scénario.
- **Pourquoi** : `RequiresCab` se lisait après l'envoi, sur le risque abaissé : un seul gestionnaire autorisait un changement Normal à risque Élevé. Décision du mainteneur du 2026-12-30 sur #947 (option A).
- **Vérifié** : `dotnet test` de l'API (712 verts ; les 10 échecs de `SshAgentTests` et `SnmpAgentTests` sont ceux de l'environnement, à l'identique sur `main`), `scripts/check-docs.py`, `scripts/check-hygiene.py`, `dotnet format whitespace --verify-no-changes`.
- **Commit** : correction de #947.
