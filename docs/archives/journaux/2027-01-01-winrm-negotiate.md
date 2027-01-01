# 2027-01-01 — Découverte : inventaire WinRM sur un Windows Server réel (CFG-57)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/ServiceConfigurationManagement/Discovery/WinRmCollector.cs` : le collecteur propose Negotiate et NTLM (`Accounts`), jamais Basic ; le refus de WMI est reconnu à son code (2150859012), qui ne dépend pas de la langue du serveur ; une classe non lue (refusée, en faute, trop lente), hors celle du système, manque à l'inventaire sans l'empêcher ; la tâche affiche les refus (`LastError`), ou échoue avec le droit à donner si rien n'a été lu.
  - `tests/Tafarina.Api.Tests/WinRmTests.cs` : le serveur factice n'annonce que Negotiate (enveloppe SPNEGO) et rend les fautes relevées sur un vrai Windows ; quatre tests ajoutés. Avec NTLM seul, cinq des sept tests échouent.
  - Aide de la tâche WinRM (`DiscoverySettings.jsx`), règle CFG-57, `exploitation.md` (droits du compte), `securite.md`, `architecture.md`, `glossaire.md`, plan d'action.
- **Pourquoi** : Windows Server 2022 et 2025 n'annoncent que Negotiate ; avec NTLM seul, aucun compte n'était authentifié, et « Remote Management Users » n'ouvre pas la lecture WMI (#1022, #531).
- **Vérifié** : depuis l'image Linux de l'API, sur Windows Server 2022 et 2025 : compte sans droit WMI, lecture refusée et motif dit ; compte autorisé à lire WMI, inventaire partiel sans logiciels ni services ; administrateur, inventaire complet ; mauvais mot de passe, 401 sans le secret dans l'erreur. Sur certains passages, après le changement des droits WMI, l'hôte a raté des classes (0x80041004) jusqu'au redémarrage de WMI : l'inventaire est alors partiel et la tâche le dit, liste de connexions vide comprise. Suite d'API complète verte. Un compte de domaine reste à essayer.
- **Commit** : inventaire WinRM par Negotiate, classes refusées tolérées et dites (CFG-57).
