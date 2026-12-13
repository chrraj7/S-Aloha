# 2026-12-09 — Assisted drafting: fixes from the code review (#539, #540, #541)

<sub>[← Archives](../readme.md)</sub>

- **What**: three defects found by the code review of steps 1 to 4 of F17.
  - #539 (RED-05, INC-16): attaching a child was never recorded (the automatic
    audit ignores identifiers), so the review did not have its date. `SetParent` adds
    an audit row on the child, field “parent incident” (`Incident.ParentField`), with
    the references of the old and the new parent; the container looks for this row by the
    reference of the major incident, and no longer a `parentId` row that the API did not write.
  - #540 (RED-07): `Facts` recognises dates and times with a single digit (“8/12/2026”,
    “9:12”) and “9 heures”, checks each occurrence of another form (and not only the
    first one), and looks for each fact whole in the sources: “8:12” is no longer
    found in “08:12”, nor “INC-2026-004” in “INC-2026-0041”. Another form stays
    accepted if the sources write it that way, word for word.
  - #541, point 1 (RED-08, OPT-24): a value declared to the pseudonymiser is replaced
    only whole (`(?<!\w)…(?!\w)`); emails are replaced before it, whole. An
    account `admin` no longer produces “COMPTE_1istrateur”, an address `10.1.2.3` no longer cuts
    `10.1.2.34`.
  - #541, point 2 (RED-08): an account `prenom.nom` that was neither author, nor requester, nor
    owner was taken for a host name, hence restored in the article. The maintainer's
    decision of 2026-12-09: the directory's accounts. The container picks out two-part
    names from the sources (`Pseudonymizer.AccountCandidates`, 50 at most, neither part of an
    email, nor a three-part name) and submits them to the API (`POST …/requests/{id}/accounts`);
    the API looks for them in the directory through the service account (`IAccountDirectory`, filter
    `Ldap:UserFilter`) and returns those that exist, which the container declares as accounts.
    Directory unreachable: an article does not go to the model (Failed, to redo), a review
    goes with the reasons only (nothing is kept there).
- **Why**: the code review of 2026-12-09 (single pass); the three rules were
  marked ✅ whereas the code fell short.
- **Tests**: `tests/SAloha.Api.Tests/AssistedDraftingTests.cs` —
  `RED_05_INC_16_le_rattachement_trace_au_journal_de_l_enfant_date_la_chronologie_de_la_revue`
  (attaching through the INC-16 route, same parent, other parent, detaching; public and internal
  history). `tests/SAloha.Features.Tests/AssistedDraftingTests.cs` — six more cases
  of RED-07, one accepted case (“depuis 8 h” written in the sources), declared account
  that does not cut “administrateur”, timeline of a review with its attaching end
  to end, account `prenom.nom` of the directory never restored in the article, directory
  unreachable (the article does not go); `LanguageModelTests.cs` — declared value whole and
  email whole, names to have checked; API —
  `RED_08_les_noms_prenom_nom_des_sources_verifies_dans_l_annuaire` (known accounts, form,
  duplicate, ceiling, 503, 409, 404; test directory `FakeAccountDirectory`);
  `DraftingCalibrationTests.cs` — attaching in the API's format. The new cases
  fail without the fixes and pass here. Container suite: 92 tests; API: classes
  `AssistedDraftingTests`, `IncidentLot3Tests`, `AuditTests`, `PerimeterRightsTests`.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `backend/Modules/IncidentManagement/Models/Entities.cs`, `backend/Core/Auth/IUserDirectory.cs`,
  `backend/Core/Auth/LdapService.cs`, `backend/Program.cs`, `backend/Core/Features/AssistedDrafting.cs`,
  `features/SAloha.Features/AssistedDrafting/` (`AssistedDrafting.cs`, `DraftingSources.cs`,
  `Facts.cs`), `features/SAloha.Features/LanguageModel/Pseudonymizer.cs`,
  `features/SAloha.Features/Host/ApiClient.cs`, their tests
- **Documentation**: `docs/reference/assisted-drafting.md` (RED-05, RED-07, RED-08),
  `docs/reference/optional-features.md` (OPT-24),
  `docs/reference/practices/incident-management.md` (INC-16), changelog note
- **Commit**: code review of F17 (#543)
