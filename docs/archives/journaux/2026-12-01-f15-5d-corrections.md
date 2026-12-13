# 2026-12-01 — F15 étapes 5d à 5i : corrections rapides

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étapes 5d à 5i du chantier F15 (#453), qui la closent. 5d : clé d'hôte SSH ou
  certificat changé (CFG-53) dans « Urgent » de la console (`management.hostKeyChanges`) et en
  notification aux gestionnaires du périmètre, une fois par empreinte (`DatedEvents`), courriel
  compris (`MailDispatch.LinkOf`, lien vers l'onglet des clés). 5e : `?next=` vers la page
  demandée, chemin interne seulement (`safeNext`), depuis `Private` et une réponse 401 ; échec de
  connexion annoncé. 5f : catalogue en cartes « Demander » (`?nouveau=1&catalogItemId=`, un
  champ de la fiche dans l'adresse préremplit le formulaire du registre sans le filtrer),
  gestion derrière « Gérer le catalogue ». 5g : `from` et `to` sur le calendrier et les gels ;
  cinq semaines navigables, gels sur les semaines, changement non urgent dans un gel signalé.
  5h : questionnaire, plusieurs objectifs ouverts, « Sans réponse seulement », « Exigence
  suivante sans réponse », progression. 5i : identifiants de règle retirés des textes affichés.
- **Pourquoi** : constats 25, 32 à 35, 61, 75, 83, 84 et 94 de l'[audit du contenu des pages](../audit-contenus-2026-11-30.md).
- **Preuve** : `HostKeyChangeF15Tests` (console des seuls gestionnaires du périmètre, une
  notification par empreinte, lien du courriel) ; `CalendrierF15Tests` (fenêtre du calendrier et
  des gels) ; `Console.f15.test.jsx` (+1), `Connexion.f15.test.jsx`, `RequestCatalog.f15.test.jsx`,
  `RecordList.f15.test.jsx` (+1, préremplissage), `ChangeSchedule.f15.test.jsx`,
  `Questionnaire.f15.test.jsx`, `textes-sans-regles.f15.test.jsx` ; tests adaptés
  (`RequestCatalog.test.jsx`, `useManagesPerimeter.test.jsx`), mêmes assertions ou plus. Les
  tests ont trouvé un défaut : un changement urgent faisait tomber le calendrier ; corrigé.
- **Fichiers** : `backend/Core/Pilotage/ConsoleController.cs`, `backend/Core/Notifications/`
  (`Notifier.cs`, `DatedEvents.cs`, `MailDispatch.cs`),
  `backend/Modules/ServiceConfigurationManagement/Models/DiscoveryEntities.cs`,
  `backend/Modules/ChangeEnablement/Controllers/` ; `frontend/src/` (`api.js`, `App.jsx`,
  `core/itemTypes.js`, `core/pages/Console.jsx`, `core/pages/Login.jsx`,
  `core/components/RecordList.jsx`, catalogue, calendrier, questionnaire, configurations)
- **Documentation** : `docs/reference/frontend.md` (connexion, catalogue, calendrier),
  `docs/reference/business-rules.md` (console), `docs/reference/architecture.md` (calendrier,
  gels), `practices/service-configuration-management.md` (CFG-53), `practices/nis2-compliance.md`
  (questionnaire), plan d'action (étape 5)
- **Commit** : F15 étapes 5d à 5i
