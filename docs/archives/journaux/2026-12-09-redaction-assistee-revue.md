# 2026-12-09 — Rédaction assistée : corrections de la revue de code (#539, #540, #541)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : trois défauts relevés par la revue de code des étapes 1 à 4 de F17.
  - #539 (RED-05, INC-16) : le rattachement d'un enfant n'était jamais tracé (l'audit
    automatique ignore les identifiants), donc la revue n'avait pas sa date. `SetParent` ajoute
    une ligne d'audit sur l'enfant, champ « incident parent » (`Incident.ParentField`), avec
    les références de l'ancien et du nouveau parent ; le conteneur cherche cette ligne par la
    référence de l'incident majeur, et non plus une ligne `parentId` que l'API n'écrivait pas.
  - #540 (RED-07) : `Facts` reconnaît les dates et heures à un chiffre (« 8/12/2026 »,
    « 9:12 ») et « 9 heures », contrôle chaque occurrence d'une autre forme (et non la
    seule première), et cherche chaque fait entier dans les sources : « 8:12 » n'est plus
    trouvé dans « 08:12 », ni « INC-2026-004 » dans « INC-2026-0041 ». Une autre forme reste
    admise si les sources l'écrivent ainsi, mot pour mot.
  - #541, point 1 (RED-08, OPT-24) : une valeur déclarée au pseudonymiseur n'est remplacée
    qu'entière (`(?<!\w)…(?!\w)`) ; les courriels sont remplacés avant elle, en entier. Un
    compte `admin` ne produit plus « COMPTE_1istrateur », une adresse `10.1.2.3` ne coupe
    plus `10.1.2.34`.
  - #541, point 2 (RED-08) : un compte `prenom.nom` qui n'était ni auteur, ni demandeur, ni
    responsable était pris pour un nom d'hôte, donc rétabli dans l'article. Décision du
    mainteneur du 2026-12-09 : les comptes de l'annuaire. Le conteneur relève les noms en deux
    parties des sources (`Pseudonymizer.AccountCandidates`, 50 au plus, ni partie d'un
    courriel, ni nom à trois parties) et les soumet à l'API (`POST …/requests/{id}/accounts`) ;
    l'API les cherche dans l'annuaire par le compte de service (`IAccountDirectory`, filtre
    `Ldap:UserFilter`) et rend ceux qui existent, que le conteneur déclare comme comptes.
    Annuaire injoignable : un article ne part pas au modèle (En échec, à refaire), une revue
    part avec les seuls motifs (rien n'y est retenu).
- **Pourquoi** : la revue de code du 2026-12-09 (passe unique) ; les trois règles étaient
  marquées ✅ alors que le code restait en deçà.
- **Tests** : `tests/SAloha.Api.Tests/AssistedDraftingTests.cs` —
  `RED_05_INC_16_le_rattachement_trace_au_journal_de_l_enfant_date_la_chronologie_de_la_revue`
  (rattachement par la route INC-16, même parent, autre parent, détachement ; historique
  public et interne). `tests/SAloha.Features.Tests/AssistedDraftingTests.cs` — six cas
  de RED-07 en plus, un cas admis (« depuis 8 h » écrit dans les sources), compte déclaré
  qui ne coupe pas « administrateur », chronologie d'une revue avec son rattachement de
  bout en bout, compte `prenom.nom` de l'annuaire jamais rétabli dans l'article, annuaire
  injoignable (l'article ne part pas) ; `LanguageModelTests.cs` — valeur déclarée entière et
  courriel entier, noms à faire vérifier ; API —
  `RED_08_les_noms_prenom_nom_des_sources_verifies_dans_l_annuaire` (comptes connus, forme,
  doublon, plafond, 503, 409, 404 ; annuaire de test `FakeAccountDirectory`) ;
  `DraftingCalibrationTests.cs` — rattachement au format de l'API. Les nouveaux cas
  échouent sans les corrections et passent ici. Suite du conteneur : 92 tests ; API : classes
  `AssistedDraftingTests`, `IncidentLot3Tests`, `AuditTests`, `PerimeterRightsTests`.
- **Fichiers** : `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `backend/Modules/IncidentManagement/Models/Entities.cs`, `backend/Core/Auth/IUserDirectory.cs`,
  `backend/Core/Auth/LdapService.cs`, `backend/Program.cs`, `backend/Core/Features/AssistedDrafting.cs`,
  `features/SAloha.Features/AssistedDrafting/` (`AssistedDrafting.cs`, `DraftingSources.cs`,
  `Facts.cs`), `features/SAloha.Features/LanguageModel/Pseudonymizer.cs`,
  `features/SAloha.Features/Host/ApiClient.cs`, leurs tests
- **Documentation** : `docs/reference/redaction-assistee.md` (RED-05, RED-07, RED-08),
  `docs/reference/fonctionnalites-optionnelles.md` (OPT-24),
  `docs/reference/processus/gestion-des-incidents.md` (INC-16), note du journal des versions
- **Commit** : revue de code de F17 (#543)
