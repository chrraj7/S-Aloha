# Audit du contenu des pages du 2026-11-30

<sub>[← Archives](readme.md)</sub>

Revue de l'interface page par page, faite sur le code de `main` (`b6e1459`) et sur les captures
de `docs/screenshots`, le 2026-11-30. Seul le **contenu** des pages est jugé : la navigation a
fait l'objet d'une refonte à part (navigation en espaces,
[#446](https://github.com/chrraj7/S-Aloha/pull/446)). Les chemins sont relatifs à
`frontend/src/`, sauf ceux de `backend/`. Les suites sont reportées au
[plan d'action](../action-plan.md#content-of-the-pages-f15) (chantier F15).

**Gravité.**
- **Haute** : bloque une tâche, barrière d'accessibilité (niveau A), perte de saisie
  possible, échéance légale ou signal de sécurité mal placé, ou fonctionnalité mise en avant
  invisible là où elle sert.
- **Moyenne** : ralentit nettement, trompe, ou se comporte autrement qu'ailleurs.
- **Basse** : finition, texte, cohérence.

Chaque constat porte un numéro unique, repris par le plan d'action.

---

## Pilotage

### Console : `core/pages/Console.jsx`

1. **Haute. Les fonctionnalités assistées sont absentes de la console.**
   - Le groupe Décisions (`Console.jsx:179-189`) liste le sas de staging mais pas les
     propositions de la CMDB assistée à décider (CMA-03).
   - Il ne liste pas non plus les pannes probables détectées par le tri (TRI-07) ;
     `ConsoleController.cs` ne renvoie ni l'un ni l'autre.
   - *Pourquoi :* la console est « ce qui requiert votre intervention » ; une proposition en
     attente ou une panne probable en sont la définition même, et ce sont deux des trois
     fonctionnalités mises en avant.
2. **Haute. Les listes n'ont pas de plafond.**
   - « CI à vérifier » rend *tous* les CI non vérifiés depuis 12 mois
     (`backend/Core/Pilotage/ConsoleController.cs:163-169`, sans `Take`), et le compteur de la
     tuile Relances les additionne.
   - Seule « Mes problèmes déclarés » est bornée, à 10 (`ConsoleController.cs:55`).
   - *Pourquoi :* un an après un import de 500 CI, la console affiche 500 lignes et noie
     l'urgent.
3. **Moyenne. Les Relances sont douze listes à plat, toutes ambre** (`Console.jsx:191-230`).
   « Mon travail » mêle à ses listes vertes six listes ambre (`Console.jsx:239-255`).
   *Pourquoi :* aucune hiérarchie ; le ton ne signifie plus rien et l'œil ne trouve pas la
   liste qui compte.
4. **Moyenne. Un même incident peut compter deux fois.** `urgent` additionne
   `mySlaIncidents` et `slaIncidents` (`Console.jsx:105`). Un gestionnaire responsable d'un
   incident en risque le voit dans deux listes, et la tuile Urgent le compte deux fois.
5. **Moyenne. La console vide ne propose rien.** « Tout est à jour » (`Console.jsx:152-160`)
   n'offre aucune suite : déclarer un incident, faire une demande, chercher une réponse.
   *Pourquoi :* c'est la page d'accueil de tous les utilisateurs, et celle d'un utilisateur
   est souvent vide.
6. **Basse. Date figée, textes NIS 2.** La date du jour est calculée au chargement du module
   (`Console.jsx:10`) : un onglet resté ouvert après minuit affiche la veille. Les libellés
   « Référentiel NIS 2 » et « évaluations NIS 2 » (`Console.jsx:109, 201, 212`) sont à
   renommer avec F12.

### Reporting : `core/pages/Reporting.jsx`, `core/pages/reporting/*`

La page est solide : filtres dans l'URL, bascule graphique / données, export CSV et PDF.

7. **Basse. Les indicateurs de l'instant ne se distinguent pas de ceux de la période.**
   « Incidents majeurs en cours » et « Changements planifiés cette semaine »
   (`reporting/Overview.jsx:32-38`) ignorent la période choisie, alors que la barre de
   filtres (`Reporting.jsx:116-139`) laisse croire que tout suit le filtre.
8. **Basse. Le titre de la matrice est trompeur.** « Matrice d'impact des priorités »
   (`reporting/Overview.jsx:48`) compte par priorité ; ce n'est pas une matrice impact ×
   urgence.
9. **Basse. Le rapport imprimé ne dit pas le périmètre** (`Reporting.jsx:154`), alors que le
   CSV le précise (`Reporting.jsx:98-99`).
10. **Basse. La mesure des fonctionnalités assistées n'est qu'en Administration.** La part de
    suggestions acceptées du tri (TRI-10) et de la CMDB assistée (CMA-10) est absente du
    reporting : les gestionnaires qui décident n'en voient jamais la qualité.

---

## Registres

### Registre commun : `core/components/RecordList.jsx`

Il sert à Incidents, Demandes, Changements, CI, Services, Accords, Connaissances,
Améliorations, Projets, Évaluations et Déclarations.

11. **Haute. Les lignes ne s'ouvrent pas au clavier.**
    - `<tr className="clickable" onClick>` (`RecordList.jsx:112`) n'a ni lien ni bouton : au
      clavier ou au lecteur d'écran, impossible d'ouvrir un enregistrement depuis onze
      registres.
    - Même défaut dans `Problems.jsx:59`, `Staging.jsx:140` et `ChangeSchedule.jsx:86`.
    - L'Inventaire fait juste, avec un vrai lien (`Inventory.jsx:27`).
    - Critère WCAG 2.1.1.
12. **Haute. Il n'y a pas de pagination.**
    - L'API rend le registre entier (`backend/Core/Records/RecordController.cs:232`) ; la
      page affiche toutes les lignes, sans total.
    - *Pourquoi :* un an d'incidents fait des milliers de lignes. Seul le journal d'audit est
      paginé (`core/pages/admin/AuditLog.jsx:17-25`).
13. **Moyenne. Les filtres vivent en état local** (`RecordList.jsx:51-54`).
    - Ils sont perdus au retour depuis une fiche et ne se partagent pas.
    - Ils empêchent les filtres prédéfinis (mes incidents, SLA en risque…) que le panneau de
      la navigation en espaces doit montrer.
    - `Problems.jsx:18-21` montre la voie : le filtre lu dans l'URL.
14. **Moyenne. Le chargement passe pour un registre vide.** La liste commence vide
    (`RecordList.jsx:50`) : pendant le chargement, le tableau affiche « Aucun incident
    enregistré. » (`RecordList.jsx:119-120`).
15. **Moyenne. La recherche n'a ni libellé ni bouton.** Le champ n'a qu'un texte indicatif et
    ne cherche qu'à la touche Entrée (`RecordList.jsx:78-79`), alors que les listes de statut
    rechargent aussitôt (`RecordList.jsx:80-89`) ; ces listes n'ont pas de libellé non plus.
16. **Moyenne. La création est un panneau sans adresse.**
    - Le formulaire s'ouvre en tête du registre (`RecordList.jsx:24-41`).
    - « Enregistrer » reste grisé sans dire quel champ manque (`RecordList.jsx:21-22, 40`).
17. **Basse. La référence est coupée sur deux lignes** (`RecordList.jsx:113`). Capture 26 :
    « INC-2026- / 0041 », alors que c'est l'identifiant que l'on cite.

### Problèmes : `modules/problem-management/pages/Problems.jsx`

18. **Moyenne. Le registre est réimplémenté à part** (`Problems.jsx:26-75`).
    - Il n'a ni « Assignés à moi » ni colonne du gestionnaire.
    - Il a son propre formulaire de création (`Problems.jsx:77-120`), dont les libellés ne
      sont pas associés aux champs (`Problems.jsx:91-115`).
    - *Pourquoi :* deux comportements à apprendre et à maintenir ; un correctif de
      `RecordList` ne s'y appliquera pas.
19. **Basse. La colonne « Actions » est un nombre nu** (`Problems.jsx:66`), sans dire combien
    sont en retard.

### Actions correctives : `modules/problem-management/pages/Actions.jsx`

20. **Moyenne. La ligne d'une action ne mène nulle part** (`Actions.jsx:43`). Seul le
    problème est un lien : pour mettre à jour une action, il faut ouvrir le problème, puis
    son onglet Actions.
21. **Basse. Le retard n'est signalé que par la couleur et un « ⚠ »** (`Actions.jsx:46-48`),
    sans texte « en retard » ; le filtre de statut n'a pas de libellé (`Actions.jsx:28`).

### Sas de staging : `modules/service-configuration-management/pages/Staging.jsx`

22. **Haute. On ne peut pas décider par lot.**
    - Chaque actif s'ouvre et se décide un par un (`Staging.jsx:133-155`).
    - Après un balayage d'une grande plage d'adresses ou un import de l'annuaire, la file
      compte des centaines d'actifs.
    - La file de la CMDB assistée, que le sas alimente, sait décider par sélection ; le sas
      ne le sait pas (« Ignorer la sélection », « Rapprocher les correspondances à 100 % »).
23. **Moyenne. Les propositions de la CMDB assistée sont invisibles dans la liste.** Le CI
    candidat ou le type proposé (CMA-08) n'apparaît que sur la fiche de l'actif
    (`StagingAsset.jsx:162-187`), pas dans la colonne « Rapprochement »
    (`Staging.jsx:146-147`).
24. **Moyenne. La vue « À traiter » est filtrée dans le navigateur, après chargement de tout
    le sas** (`Staging.jsx:89`) : c'est lent à grande échelle, et il n'y a pas de pagination.
25. **Basse. Le texte cite un identifiant de règle**, « (CFG-40) » (`Staging.jsx:99`) ; voir
    le constat 94.

### CMDB assistée : `modules/service-configuration-management/pages/AssistedCmdb.jsx`

26. **Haute. La file des propositions, c'est-à-dire le travail, vient en dernier.** Elle est
    sous le formulaire de lancement et sous l'historique des analyses
    (`AssistedCmdb.jsx:193-198`). Capture 28 : la file commence sous la ligne de flottaison.
    *Pourquoi :* un gestionnaire qui revient sur la page vient décider, pas relancer.
27. **Moyenne. Ni « tout sélectionner », ni filtre par périmètre ou par CI.** L'en-tête du
    tableau n'a pas de case de sélection (`AssistedCmdb.jsx:133`) ; le seul filtre porte sur
    la tâche (`AssistedCmdb.jsx:121-126`).
28. **Moyenne. Les décisions par lot partent sans progression ni verrou**
    (`AssistedCmdb.jsx:103-114`). Les boutons restent actifs pendant le traitement : un double
    clic décide deux fois, et l'on ne voit pas « 12 / 40 ».
29. **Basse. Le gestionnaire ne voit ni sa mesure ni un texte court.** La mesure (CMA-10)
    n'est qu'en Administration, et l'introduction fait quatre lignes
    (`AssistedCmdb.jsx:188-191`).

### Inventaire : `modules/service-configuration-management/pages/Inventory.jsx`

30. **Moyenne. « Gouvernance incomplète » n'est signalée que par la couleur de la ligne**
    (`warn-row`, `Inventory.jsx:25`). Critère WCAG 1.4.1.
31. **Basse. Les tuiles d'indicateurs ne filtrent pas.** « Fin de support dépassée : 3 »
    (`Inventory.jsx:114-124`) ne filtre pas la liste, alors que le filtre existe
    (`Inventory.jsx:133-137`).

### Calendrier des changements : `modules/change-enablement/pages/ChangeSchedule.jsx`

32. **Moyenne. Ce « calendrier » n'a pas de calendrier.** Ce sont des tableaux par semaine
    (`ChangeSchedule.jsx:78-102`), sur une fenêtre fixe « de la semaine dernière à venir »
    (`ChangeSchedule.jsx:75`), sans navigation dans le temps.
33. **Moyenne. Les périodes de gel sont dans une carte à part** (`ChangeSchedule.jsx:34-50,
    76`), pas placées sur les semaines. On ne voit pas qu'un changement tombe dans un gel ;
    seuls les conflits de CI sont marqués (`ChangeSchedule.jsx:87-94`).

### Catalogue de demandes : `modules/service-request-management/pages/RequestCatalog.jsx`

34. **Moyenne. Le catalogue est un tableau de gestion, même pour l'utilisateur**
    (`RequestCatalog.jsx:84-98`). Aucun bouton « Demander » sur un modèle : l'utilisateur
    passe par le registre et une liste « Modèle du catalogue »
    (`service-request-management/config.jsx:48-50`). *Pourquoi :* en libre-service, le
    catalogue est la porte d'entrée.
35. **Basse. Les colonnes de gestion sont montrées à tous** (`RequestCatalog.jsx:85, 93-94`) :
    groupe d'exécution AD, statut « Désactivé ».

### Modèles de changement standard : `modules/change-enablement/pages/StandardChanges.jsx`

36. **Basse. Rien ne lance un changement depuis un modèle.** La page dit qu'un changement
    Standard « se crée depuis un modèle » (`StandardChanges.jsx:46`), mais aucune action
    « Créer un changement » n'y figure (`StandardChanges.jsx:73-84`).
37. **Basse. Les modèles suspendus ne se repèrent qu'à la ligne.** Le bouton « Revoir » est
    dans la colonne d'actions (`StandardChanges.jsx:82`), sans signal en tête de page.

---

## Fiches

### Fiche commune : `core/components/RecordDetail.jsx`

Elle sert à toutes les fiches, sauf celles d'un problème et d'un actif du sas.

38. **Haute. Les transitions passent par une liste « Statut » et « Enregistrer ».**
    - `StatusField.jsx:15-22`, `RecordDetail.jsx:68-70, 77` : il n'y a pas de bouton nommé
      par l'étape (« Prendre en charge », « Résoudre », « Autoriser »), pourtant prévus
      (`docs/reference/frontend.md:352`, 🔜).
    - L'action principale de la fiche est cachée dans une liste, mêlée à l'édition ; les
      champs qu'exige la transition (résolution, motif) sont ailleurs dans le formulaire.
39. **Haute. Une action d'encadré efface la saisie en cours.**
    - Chaque action d'un encadré recharge la fiche : appliquer une suggestion, rattacher,
      qualifier, enregistrer les attributs.
    - Le formulaire est alors recréé par sa clé (`RecordDetail.jsx:105, 137`) : ce qui
      n'était pas enregistré disparaît sans avertissement.
    - Rien n'avertit non plus en changeant d'onglet ou de page.
40. **Haute. Ce qui presse vient après le formulaire.** Les encadrés sont rendus sous le
    formulaire d'édition entier (`RecordDetail.jsx:136-139`) : panne probable, suggestions,
    échéances légales, propositions de la CMDB assistée. Voir les constats 49, 57 et 64.
41. **Moyenne. Une fiche s'ouvre toujours sur le formulaire d'édition**
    (`RecordDetail.jsx:103, 107`), même quand la page sert à autre chose : lire un article,
    répondre à un questionnaire, suivre un tableau de projet. Il n'existe pas de vue de
    lecture.
42. **Moyenne. Un mur de règles s'affiche sous le titre.**
    - `config.help` affiche 5 à 8 lignes de règles sur chaque fiche
      (`RecordDetail.jsx:128` ; `incident-management/config.jsx:74`,
      `service-request-management/config.jsx:43`, `regulatory-notifications/config.jsx:70` ;
      capture 10).
    - Elles sont toujours visibles, même pour un habitué, et loin du champ ou de la
      transition qu'elles expliquent.
43. **Basse. Les onglets ne disent pas ce qu'ils contiennent** (`RecordDetail.jsx:115-117`).
    Seule la fiche d'un problème compte ses actions ; on ne sait pas qu'il y a des
    commentaires ou des pièces jointes sans ouvrir l'onglet.

### Onglets communs : `core/components/Attachments.jsx`, `LinkedItems.jsx`, `Comments.jsx`

44. **Haute. On ne peut pas joindre un fichier au clavier.**
    - `<input type="file" hidden>` dans un `<label class="btn">` (`Attachments.jsx:48-50`) :
      le libellé ne prend pas le focus, et le champ caché non plus.
    - Même montage pour l'import des constructeurs (`DiscoverySettings.jsx:459`).
    - Critère WCAG 2.1.1.
45. **Moyenne. Lier exige de connaître la référence exacte.** `LinkedItems.jsx:48-50` : ni
    recherche ni suggestion, champ sans libellé. Le bouton de retrait « × » n'a que « × »
    comme nom accessible (`LinkedItems.jsx:41`, `Comments.jsx:38`).

### Formulaire commun : `core/components/RecordForm.jsx`, `StatusField.jsx`

46. **Haute. Les libellés ne sont pas associés aux champs.**
    - `<label>{fd.label}` n'a pas de `htmlFor` (`RecordForm.jsx:129`, `StatusField.jsx:16`) :
      aucun champ de création ni de fiche n'a de nom accessible, et cliquer le libellé ne
      donne pas le focus.
    - Même défaut dans `Problems.jsx:91-115`, `ProblemDetail.jsx:187-228` et
      `admin/Perimeters.jsx:33-35`.
    - Critères WCAG 1.3.1 et 4.1.2.
47. **Moyenne. Les champs de toutes les étapes s'affichent à la fois.** Un incident Nouveau
    montre « Motif d'escalade », « Résolution », « Code de résolution », « Motif d'attente »
    et « Motif de réouverture » (`incident-management/config.jsx:35-48`, capture 10).
    `create: false` ne les cache qu'à la création ; la condition `when`
    (`RecordForm.jsx:25`) existe mais ne sert pas ici.
48. **Moyenne. L'Admin peut forcer une transition d'un seul clic.** Il voit dans la même liste
    tous les statuts « (transition forcée) » (`StatusField.jsx:12, 20`), juste à côté des
    transitions normales.

### Fiche incident : `modules/incident-management/pages/IncidentDetail.jsx`

49. **Haute. « Panne probable » et les suggestions du tri sont sous le formulaire**
    (`IncidentDetail.jsx:200-204`). Le bandeau (TRI-07) et ses deux décisions (rattacher,
    déclarer majeur) arrivent après une quinzaine de champs ; capture 10 : le formulaire
    remplit l'écran. *Pourquoi :* c'est l'information la plus urgente de la fiche, et une
    fonctionnalité mise en avant.
50. **Moyenne. Sept blocs s'empilent dans « Informations »** (`IncidentDetail.jsx:200-204`) :
    formulaire, panne probable, suggestions, déclarations réglementaires, même panne, cause
    sous-jacente, cas similaires, sans hiérarchie.
51. **Moyenne. À la saisie, le tri arrive loin des champs qu'il remplit.**
    - Les suggestions s'affichent sous tout le formulaire (`RecordList.jsx:35-39`,
      `TriageSuggestions.jsx:43`), sans annonce aux lecteurs d'écran (`aria-live`).
    - « Incidents ouverts proches » n'offre pas « Rattacher à… » (`TriageSuggestions.jsx:53-58`).
      Capture 26 : quatre incidents VPN ouverts, et l'utilisateur en crée un cinquième.
52. **Basse. La qualification renvoie au formulaire au lieu d'agir.** Elle invite à cocher
    « la case Incident majeur » du formulaire (`IncidentDetail.jsx:144`) au lieu d'offrir
    l'action.

### Fiche problème : `modules/problem-management/pages/ProblemDetail.jsx`

53. **Moyenne. La fiche est réimplémentée hors de `RecordDetail`**
    (`ProblemDetail.jsx:110-158`, onglet Informations `ProblemDetail.jsx:160-246`). Il n'y a
    pas d'onglet « Pièces jointes » (`ProblemDetail.jsx:143-144`), contrairement aux onglets
    communs. Les correctifs de la fiche commune ne s'y appliqueront pas.
54. **Basse. Le non-gestionnaire voit le formulaire entier désactivé**, avec une phrase en
    bas (`ProblemDetail.jsx:236-238`), plutôt qu'une vue de lecture.

### Fiche CI : `modules/service-configuration-management/pages/ConfigurationItemDetail.jsx`

55. **Moyenne. Deux formulaires et deux « Enregistrer » sur le même onglet.** Le formulaire
    commun est suivi de « Attributs » (`ConfigurationItemDetail.jsx:120-145`), dont
    l'enregistrement recharge la fiche et efface la saisie du premier (constat 39).
56. **Basse. Les informations sont rangées selon deux logiques.** « Relations et impact » est
    un onglet, mais « Vérification » (CFG-15) et « Découverte » sont des cartes sous le
    formulaire (`ConfigurationItemDetail.jsx:161, 185`).
57. **Moyenne. Les propositions de la CMDB assistée sont sous le formulaire**
    (`ConfigurationItemDetail.jsx:206`), là où le gestionnaire ne les voit pas en ouvrant la
    fiche.

### Fiche projet : `modules/project-management/pages/ProjectDetail.jsx`

Le tableau est bon : glisser-déposer, avec une liste de statut sur chaque carte comme
alternative au clavier (capture 17).

58. **Basse. La fiche s'ouvre sur « Informations »**, alors que l'équipe vient pour le
    tableau ou le backlog (constat 41).
59. **Basse. L'en-tête est une seule phrase.** « Créé par… · Scrum · Validé par… le… ·
    Budget 60 000 » passe à la ligne au milieu d'une date (capture 17).

### Fiche évaluation : `modules/compliance-assessment/pages/AssessmentDetail.jsx`

Avec `components/Questionnaire.jsx` et `components/Synthesis.jsx`.

60. **Moyenne. Le travail et le résultat sont cachés derrière les métadonnées.** La fiche
    s'ouvre sur le formulaire ; le questionnaire est le 2e onglet et la synthèse le 3e
    (`AssessmentDetail.jsx:10-14`).
61. **Moyenne. Le questionnaire n'aide pas à finir.** Un seul objectif s'ouvre à la fois
    (`Questionnaire.jsx:124`), sans filtre « sans réponse » ni « suivante sans réponse ».
    Capture 18 : 91 exigences répondues sur 152.
62. **Basse. Un pilier sans réponse a l'air d'avoir une valeur.** Il est affiché avec une
    amorce de barre et « — » (capture 18 : Défense, Résilience). Le libellé « Conformité
    NIS 2 » du retour est à renommer avec F12.

### Fiche déclaration : `modules/regulatory-notifications/pages/DeclarationDetail.jsx`

63. **Moyenne. Le message des rubriques renvoie à un onglet qui n'existe pas.** Il cite
    « l'onglet Détails » (`DeclarationDetail.jsx:50`), alors que les onglets sont
    Informations, Liens, Commentaires…
64. **Haute. Les échéances légales viennent après tout le formulaire**
    (`DeclarationDetail.jsx:56`, `RecordDetail.jsx:136-138`). L'alerte à 24 h, la
    notification à 72 h et le rapport final sont la dernière chose de la page.
65. **Moyenne. Aucun temps restant n'est affiché.** On ne voit que des dates
    (`DeclarationDetail.jsx:22`), et le badge de retard n'arrive qu'une fois l'échéance passée
    (`DeclarationDetail.jsx:24`). Pour un délai de 24 h, l'information utile est « reste 5 h ».
66. **Moyenne. Enregistrer un envoi, c'est saisir une date dans le formulaire**
    (`regulatory-notifications/config.jsx:55-58`). Il n'y a pas d'action « Alerte précoce
    envoyée » ; le contenu se fige à l'envoi (DRG-07) sans que la page le dise.

### Fiche d'un actif du sas : `modules/service-configuration-management/pages/StagingAsset.jsx`

La CMDB assistée y est bien placée, dans le bloc de décision.

67. **Moyenne. Il n'y a pas d'« actif suivant ».** Après une décision, on revient à la liste
    (`StagingAsset.jsx:225, 241`) : sur une file de centaines d'actifs, chaque décision coûte
    trois clics et un rechargement.
68. **Basse. La décision précède les preuves.** « Votre décision » (`StagingAsset.jsx:261`)
    vient avant « Ce que la découverte a vu » et « Rapprochement »
    (`StagingAsset.jsx:262-265`).
69. **Basse. Les confirmations sont celles du navigateur.** `window.confirm`
    (`StagingAsset.jsx:195, 219, 240`), alors que l'application a sa propre boîte de
    dialogue ; voir le constat 92.

### Fiche article : `modules/knowledge-management/pages/ArticleDetail.jsx`

70. **Moyenne. Un article s'ouvre sur sa source Markdown, pas sur « Lecture »**
    (`ArticleDetail.jsx:119`, `RecordDetail.jsx:103`), alors que la plupart viennent le lire.
71. **Basse. Le cycle de l'article et ses versions sont sous le formulaire**
    (`ArticleDetail.jsx:120`).

---

## Réglages

### Préférences et jetons d'accès : `core/pages/Preferences.jsx`, `core/pages/AccessTokens.jsx`

72. **Haute. Le serveur MCP n'a pas de mode d'emploi.**
    - La page ne donne que l'adresse (`AccessTokens.jsx:36-37`) : pas d'exemple de
      configuration d'un client (en-tête `Authorization: Bearer …`), pas d'essai, rien sur ce
      que l'assistant pourra lire.
    - *Pourquoi :* c'est l'une des trois fonctionnalités mises en avant, et l'utilisateur ne
      sait pas passer du jeton à l'usage.
73. **Moyenne. « Copier » ne confirme rien** (`AccessTokens.jsx:31, 37, 41`).
    - Pas de « Copié ».
    - Sans presse-papiers (adresse en `http`), il ne se passe rien, sans un mot.
    - C'est risqué pour un jeton qui ne s'affiche qu'une fois.
74. **Basse. Erreurs mal annoncées, page mal présentée.**
    - Les erreurs sont annoncées en `role="status"` (`AccessTokens.jsx:38`).
    - « Mes préférences » ne parle que des courriels (`Preferences.jsx:21-22`), puis ajoute
      les jetons sans introduction (`Preferences.jsx:41`).

### Paramétrage

Catégories, Convention de nommage, Découverte du réseau, Référentiel NIS 2.

75. **Moyenne. Un changement de clé SSH ou de certificat n'apparaît que dans le 4e onglet de
    la découverte** (`DiscoverySettings.jsx:398-411`), ni sur la console ni en notification.
    *Pourquoi :* c'est un signal de sécurité (interception possible), pas un réglage.
76. **Basse. La convention de nommage a huit boutons « Enregistrer ».** Huit cartes ont
    chacune le leur (`AssistedCmdb.jsx:229-244`) ; on ne sait pas ce qui reste à enregistrer.
77. **Basse. « Référentiel NIS 2 » est à renommer avec F12** (`ReferentialSettings.jsx:34`) :
    la page deviendra « Référentiels », avec les onglets NIS 2 et Importés.

### Fonctionnalités optionnelles : `core/pages/admin/OptionalFeatures.jsx`

78. **Haute. Le prérequis de la CMDB assistée est réglé en bas de page.** Le modèle de
    langage (OPT-03) vient après les trois cartes (`OptionalFeatures.jsx:80-82`). L'Admin
    clique « Activer », se voit refuser, et doit chercher la carte plus bas.
79. **Moyenne. Une page-fleuve.** Chaque carte embarque tous ses réglages et sa mesure
    (`OptionalFeatures.jsx:59-63`), sans résumé des trois états en tête ni ancres.
80. **Basse. Activer ou couper passe par une confirmation du navigateur**
    (`OptionalFeatures.jsx:26`).

### Autres pages d'administration

Utilisateurs, Périmètres, Index, Messagerie et stockage, Santé, Journal d'audit, Doublons.

81. **Basse. Du jargon d'exploitation dans les introductions.** « Fusionnés par rang »
    (`SearchIndexAdmin.jsx:23`), « clé `Discovery:VaultKey` »
    (`admin/PlatformSettings.jsx:119`).
82. **Basse. L'état des conteneurs se lit à deux endroits sans lien.** « Santé » et
    « Fonctionnalités optionnelles » le donnent chacune (`OptionalFeatures.jsx:39-41`), sans
    renvoi de l'une à l'autre.

---

## Connexion : `core/pages/Login.jsx`

83. **Moyenne. La page demandée est perdue.** Après la connexion, on arrive toujours sur la
    console (`Login.jsx:35`, `App.jsx:65` : `Navigate` sans état). Un lien de notification
    ou une fiche partagée mènent à la console.
84. **Moyenne. L'échec de connexion n'est pas annoncé** : l'erreur n'a pas `role="alert"`
    (`Login.jsx:92`).
85. **Basse. Le libellé n'est pas aligné sur la décision D4.** « Plateforme ITIL de la DSI »
    et « Plateforme ITIL » (`Login.jsx:53, 85`) doivent devenir « Gestion des services IT ».
86. **Basse. La page promet les trois fonctionnalités assistées même coupées**
    (`Login.jsx:11-20`). C'est défendable sur une page de présentation, à condition de
    l'assumer.

---

## Constats transverses

87. **Basse. Les statuts ne s'affichent pas partout de la même façon.**
    - Badges du registre par `StatusBadge`, mais classe bricolée à partir du libellé
      (`Console.jsx:8`, `Problems.jsx:62`).
    - Statut en texte nu (`Actions.jsx:45`, `RequestCatalog.jsx:94`).
    - Le même statut change d'aspect d'une page à l'autre.
88. **Moyenne. Les messages de retour ne suivent pas de règle.**
    - Une réussite s'affiche dans un bloc `.error` recoloré (`RecordDetail.jsx:63`,
      `admin/PerimeterDetail.jsx:41`).
    - Des erreurs sont en `role="status"` (`admin/PlatformSettings.jsx:17`,
      `AccessTokens.jsx:38`).
    - Beaucoup d'erreurs n'ont aucun rôle (`Console.jsx:84`, `RecordList.jsx:74`,
      `Problems.jsx:36`, `Login.jsx:92`).
89. **Moyenne. Les chargements ne ressemblent pas à des chargements.** Ce sont des
    « Chargement… » en texte brut, ou rien du tout (constat 14) : aucun squelette, et des
    pages qui sautent à l'arrivée des données.
90. **Basse. Les onglets n'ont pas l'ARIA complète.**
    - `role="tab"` sans `aria-controls` ni `tabpanel`, et sans flèches du clavier :
      `RecordDetail.jsx:130-134`, `Reporting.jsx:141-151`, `Inventory.jsx:127-129`,
      `ProblemDetail.jsx:142-147`.
91. **Basse. Les styles en ligne contournent les jetons.** Trente-quatre styles en ligne utilisent
    `var(--navy)` (alias historique, `frontend.md:400-402`), par exemple
    `RecordList.jsx:25`, `ChangeSchedule.jsx:34, 80` et `LinkedItems.jsx:26`.
92. **Basse. Treize confirmations `window.confirm`** dans sept fichiers (découverte, sas,
    commentaires, jetons, périmètres, fonctionnalités, projets), alors que `DeleteDialog`
    existe.
93. **Basse. Les dates sont formatées de trois façons**, `dateFr`, `toLocaleDateString` et
    `dateTimeFr` (`ProblemDetail.jsx:133-134`, `Actions.jsx:47`).
94. **Basse. Des identifiants de règle apparaissent dans les textes affichés.**
    « (CFG-40) » (`Staging.jsx:99`), « (SOC-22) » (`admin/PlatformSettings.jsx:38`),
    « (OPT-25) » (`admin/AssistedCmdbSettings.jsx:92`), « (DRG-05) », « (DRG-07) »,
    « (DRG-10) » (`regulatory-notifications/config.jsx:35-55`), « (CFG-43) »
    (`service-configuration-management/config.jsx:48`). Ce sont des références internes
    sans sens pour l'utilisateur.

---

## Synthèse par gravité

| Gravité | Nombre | Constats |
|---|---|---|
| **Haute** | 15 | 1, 2, 11, 12, 22, 26, 38, 39, 40, 44, 46, 49, 64, 72, 78 |
| **Moyenne** | 41 | 3, 4, 5, 13, 14, 15, 16, 18, 20, 23, 24, 27, 28, 30, 32, 33, 34, 41, 42, 45, 47, 48, 50, 51, 53, 55, 57, 60, 61, 63, 65, 66, 67, 70, 73, 75, 79, 83, 84, 88, 89 |
| **Basse** | 38 | 6, 7, 8, 9, 10, 17, 19, 21, 25, 29, 31, 35, 36, 37, 43, 52, 54, 56, 58, 59, 62, 68, 69, 71, 74, 76, 77, 80, 81, 82, 85, 86, 87, 90, 91, 92, 93, 94 |

### Par page

| Groupe | Page | Haute | Moyenne | Basse | Total |
|---|---|---|---|---|---|
| Pilotage | Console | 2 | 3 | 1 | 6 |
| Pilotage | Reporting | 0 | 0 | 4 | 4 |
| Registres | Registre commun | 2 | 4 | 1 | 7 |
| Registres | Problèmes | 0 | 1 | 1 | 2 |
| Registres | Actions correctives | 0 | 1 | 1 | 2 |
| Registres | Sas de staging | 1 | 2 | 1 | 4 |
| Registres | CMDB assistée | 1 | 2 | 1 | 4 |
| Registres | Inventaire | 0 | 1 | 1 | 2 |
| Registres | Calendrier des changements | 0 | 2 | 0 | 2 |
| Registres | Catalogue de demandes | 0 | 1 | 1 | 2 |
| Registres | Modèles de changement standard | 0 | 0 | 2 | 2 |
| Fiches | Fiche commune | 3 | 2 | 1 | 6 |
| Fiches | Onglets communs | 1 | 1 | 0 | 2 |
| Fiches | Formulaire commun | 1 | 2 | 0 | 3 |
| Fiches | Fiche incident | 1 | 2 | 1 | 4 |
| Fiches | Fiche problème | 0 | 1 | 1 | 2 |
| Fiches | Fiche CI | 0 | 2 | 1 | 3 |
| Fiches | Fiche projet | 0 | 0 | 2 | 2 |
| Fiches | Fiche évaluation | 0 | 2 | 1 | 3 |
| Fiches | Fiche déclaration | 1 | 3 | 0 | 4 |
| Fiches | Fiche d'un actif du sas | 0 | 1 | 2 | 3 |
| Fiches | Fiche article | 0 | 1 | 1 | 2 |
| Réglages | Préférences et jetons d'accès | 1 | 1 | 1 | 3 |
| Réglages | Paramétrage | 0 | 1 | 2 | 3 |
| Réglages | Fonctionnalités optionnelles | 1 | 1 | 1 | 3 |
| Réglages | Autres pages d'administration | 0 | 0 | 2 | 2 |
| Connexion | Connexion | 0 | 2 | 2 | 4 |
| — | Transverses | 0 | 2 | 6 | 8 |
| | **Total** | **15** | **41** | **38** | **94** |

**Lecture.** Les 15 constats graves se concentrent sur quatre zones, qui touchent presque
toutes les pages :
- la **fiche commune et son formulaire** : 38, 39, 40, 44, 46, cinq constats qui valent pour
  toutes les fiches ;
- le **registre commun** : 11, 12, pour onze registres ;
- la **console** : 1, 2 ;
- les **files de décision** : sas (22) et CMDB assistée (26).

Viennent ensuite quatre constats graves propres à une page : la **fiche incident** (panne
probable sous le formulaire, 49), la **fiche déclaration** (échéances légales en bas, 64), le
**serveur MCP** (pas de mode d'emploi, 72) et les **fonctionnalités optionnelles** (prérequis
en bas de page, 78).

Le chantier F15 du plan d'action traite ces pages en premier, la saisie protégée en tête.
