# Journal des versions

Les changements notables de chaque version, pour qui installe et met à jour Tafarina
(S-Aloha jusqu'à la version 1.3.0).
Format inspiré de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/) ; versions selon
le [versionnage sémantique](https://semver.org/lang/fr/).

La première version publiée est la **1.0.0**, stable. Les préversions 0.1.0 et 0.2.0 ont été
retirées le 2026-10-23 ; leurs sections, conservées ci-dessous, sont devenues des étapes datées
du développement. Lire la section **Mise à jour** de chaque version avant de mettre à jour une
installation.

Le détail au jour le jour (sujets traités, raisons, commits) est dans les
[journaux](docs/archives/readme.md) ; les notes complètes de chaque version dans les
[releases](https://github.com/tafarina-project/tafarina/releases). Les notes des
dernières fusions attendent dans [`changelog.d/`](changelog.d/readme.md) d'être versées
ci-dessous, chaque lundi.

## Non publié

## [1.5.2] — 2027-01-01

Version de sécurité et de corrections : **mise à jour recommandée à toute installation**, et d'abord à celles
qui déploient l'agent d'inventaire. Un poste qui s'enrôle sous un nom déjà connu attend l'accord d'un
gestionnaire, et un rapport qui désigne un équipement d'un autre nom est un conflit à trancher. Quinze
corrections suivent, des incidents à la continuité ; les références passent la 9 999e fiche de l'année. Deux
migrations de la base, additives. Images
`ghcr.io/tafarina-project/tafarina-{api,web,features,mcp,annuaire-demo}:v1.5.2` et `latest`.

**Réserves** : la validation du certificat d'un hyperviseur n'a pas été essayée sur un Proxmox VE ou un
vCenter réel ; l'essai de marche de sept jours de Sompitra 0.1.2 se termine le 2027-01-06 ; les autres
réserves de la 1.5.0 demeurent.

### Corrigé

- **Conformité NIS 2** : une action d'amélioration renommée depuis sa fiche reste celle de son écart dans la synthèse et l'export, et l'écart ne peut plus en recevoir une seconde (NIS-14, NIS-15).

- **Demandes** : le changement né de la requalification d'une demande a pour demandeur l'auteur de la demande, et non le gestionnaire qui requalifie ; l'auteur est notifié de l'autorisation ou du rejet du changement, le gestionnaire qui a requalifié peut l'autoriser, et la description cite qui a requalifié (REQ-12, CHG-17, CHG-21, CHG-24).

- **Continuité** : démarré, un exercice garde son type, son format et ses services visés (sauf une activation réelle En cours), et un participant dont la présence est notée ne se retire plus ; le plan et les temps mesurés ne se perdent plus (SCM-12, SCM-04).

- **Références** : après la 9 999e fiche d'une pratique dans l'année, les créations continuent (`…-10000`, `…-10001`) au lieu d'échouer jusqu'au 1er janvier (SOC-01).

- **Incidents** : la marque « sécurité » ne se retire plus tant qu'une déclaration réglementaire, même créée à la main, est en cours ; l'incident ne se clôt plus en laissant une déclaration inmodifiable (INC-40, INC-43).

- **Journal d'audit** : les dates saisies (début d'un incident, prise de connaissance et dates d'envoi d'une déclaration réglementaire, début d'un exercice de continuité), le type de responsable et les identifiants sans libellé (incident parent, modèle standard…) se tracent désormais avec l'ancienne et la nouvelle valeur. Seuls restent hors du journal les champs nommés un à un : horodatages et auteurs posés par une transition, échéances calculées, identifiants doublés d'un libellé déjà tracé (SOC-20, #925).

- **Niveaux de service** : un incident déclaré le dernier jour de validité d'un SLA reçoit son échéance ; les jours de validité se comptent dans le fuseau de l'organisation (SLM-04, INC-21).

- **Incidents** : un enfant En attente résolu avec son parent voit son échéance prolongée de son attente ; un incident En attente n'est plus compté hors SLA au tableau de bord ni manqué au respect mesuré du mois (INC-22, INC-24).

- **Continuité** : un cycle de dépendances ne vide plus le plan d'un service dans le dossier hors ligne ; ses CI partagent une vague, signalée, et le reste du service suit (SCM-42).

- **Déclarations réglementaires** : le contenu envoyé garde la malveillance supposée, les effets transfrontières, les catégories de données et le nombre de personnes ; une déclaration créée à la main est notifiée aux gestionnaires, une édition ne l'est plus (DRG-08, DRG-13).

- **Changements** : deux gestionnaires homonymes autorisent un changement à risque Élevé ; deux approbations du CAB envoyées en même temps l'autorisent au lieu de le laisser Évalué (CHG-20).

- **Nettoyage des doublons** : un incident parent fusionné dans un autre ne laisse plus ses enfants sans parent ; ils sont rattachés à l'incident conservé, et la fusion le dit. Elle est refusée si l'incident conservé est clos ou lui-même rattaché à un parent (ADM-41).

- **Preuve de la découverte (NIS 2)** : une identité d'agent d'inventaire en attente d'accord n'est plus comptée parmi les agents actifs ou silencieux de l'état de la découverte joint à une évaluation (NIS-25, CFG-59).

- **Journal d'audit** : l'onglet « Historique » d'un projet trace désormais sa création, ses champs modifiés et ses transitions, et celui d'une évaluation NIS 2 trace chaque réponse (score, non applicable, justification), avec l'ancienne et la nouvelle valeur (SOC-20, #925).

- **Conformité NIS 2** : un écart dont l'action d'amélioration est abandonnée n'est plus une impasse silencieuse : la synthèse le signale sous l'action (« À reproposer depuis sa fiche »), et une nouvelle création répond « Cet écart est traité par AMI-…, abandonnée : la reproposer depuis sa fiche. » (NIS-15, #931).

### Sécurité

- **Agent d'inventaire** : un poste qui s'enrôle sous un nom déjà connu du périmètre (un agent en place, ou un CI d'équipement de la CMDB) attend l'accord d'un gestionnaire ; d'ici là, ses rapports sont différés (429), rien n'entre au sas et l'agent en place reste actif. Un nom inconnu du périmètre s'enrôle comme avant (CFG-59).

- **Agent d'inventaire** : l'accord ou le refus se donne dans l'onglet « Agents d'inventaire » de la découverte, après confirmation ; « Accorder les N agents en attente » accorde tout un déploiement ; plusieurs identités en attente sous un même nom s'accordent une à une. Une identité en attente est signalée « En attente d'accord » dans la liste et dans les relances de la console (CFG-59, CFG-62). Par l'API : `POST /api/discovery/agents/approve`.

- **Agent d'inventaire** : un rapport d'agent rapproché, par son numéro de série ou son adresse MAC, d'un CI dont le titre n'est ni le nom complet ni le nom court du poste met l'actif En conflit, à trancher par un gestionnaire, au lieu de mettre le CI à jour ; tranché en faveur du CI, le conflit ne revient pas aux rapports suivants. Un poste rapproché d'un CI à son nom passe comme avant (CFG-60).

- **Agent d'inventaire** : le premier rapport d'un poste réenrôlé est comparé au CI du poste ; un numéro de série ou une adresse MAC que le CI contredit met l'actif En conflit, à trancher par un gestionnaire, au lieu de mettre le CI à jour. Ce contrôle porte désormais sur le rapport lui-même, et non sur l'identification que l'actif garde des rapports précédents (CFG-60).

### Mise à jour

- **Avant de commencer** : sauvegarder la base. La mise à jour se fait directement depuis la 1.5.1 ; depuis une version plus ancienne, suivre aussi les consignes des versions sautées, ci-dessous.

- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou `TAFARINA_VERSION=v1.5.2` pour figer cette version. La base se migre au premier démarrage : quatre colonnes s'ajoutent, rien ne se perd. Depuis la 1.5.1, `docker-compose.yml` n'a aucun réglage à reprendre.

- **Agents d'inventaire en place** : rien à réinstaller, ils restent actifs sans accord ; la version 1.4.1 de l'agent reste la dernière, même si la page des agents la signale comme antérieure.

- **Nouveaux enrôlements** : un poste réinstallé, ou déjà présent dans la CMDB, attend désormais l'accord d'un gestionnaire ; prévoir cet accord dans un déploiement (« Accorder les N agents en attente »). Un CI au titre libre (« Portable de l'accueil ») rapproché par un premier rapport est à trancher une fois.

- **Niveaux de service** : au premier démarrage, un incident déclaré le dernier jour de validité d'un SLA reçoit l'échéance qui lui manquait ; il peut apparaître hors SLA, et le respect mesuré d'un mois passé peut changer.

- **Conformité NIS 2** : une action d'amélioration déjà renommée avant la mise à jour n'est pas retrouvée ; son écart paraît encore sans action.

- **Références** : un outil qui lit les références doit accepter plus de quatre chiffres après l'année (`INC-2027-10000`).

## [1.5.1] — 2026-12-30

Version de sécurité : **mise à jour recommandée à toute installation**. Des lectures d'un périmètre à
l'autre sont fermées (catalogue des services, relations d'un CI, historique, conflits de calendrier),
ainsi que les notes de travail au demandeur qui se désigne responsable. Un agent d'inventaire ne
décrit que son poste, un hyperviseur au certificat validé n'accepte plus un certificat qui ne l'est pas,
et les conteneurs tournent sans droits root. Le poste de pilotage de la capacité de reconstruction
montre en plus les scores NIS 2 déclarés. Une migration de la base, additive. Images
`ghcr.io/tafarina-project/tafarina-{api,web,features,mcp,annuaire-demo}:v1.5.1` et `latest`.

**Réserves** : la validation du certificat d'un hyperviseur n'a pas été essayée sur un Proxmox VE ou un
vCenter réel ; après 9 999 fiches d'une même pratique dans l'année, plus aucune ne se crée
([#923](https://github.com/tafarina-project/tafarina/issues/923)) ; l'essai de marche de sept jours de
Sompitra 0.1.2 se termine le 2027-01-06 ; les réserves de la 1.5.0 demeurent, sauf l'affichage des
scores NIS 2 déclarés, fait.

### Ajouté

- **Continuité des services** : le poste de pilotage de la capacité de reconstruction montre, à côté du calculé, le déclaré : pour chaque périmètre, sa dernière évaluation NIS 2 validée, vers sa fiche, et les scores de ses thématiques de continuité, de crise et d'exercices (SCM-30, NIS-10).

### Corrigé

- **Accessibilité** : le nom lu d'un onglet du tableau de bord qui porte une pastille d'alertes sépare le libellé du compte (« Incidents 3 alerte(s) », et non « Incidents3 alerte(s) »), comme les onglets d'une fiche (#917).

### Sécurité

- **Agents d'inventaire** : un agent ne décrit que le poste où il est enrôlé, un rapport qui désigne un autre équipement est un conflit à trancher ; ses mises à jour de la CMDB sont à son nom dans le journal d'audit ; le nombre d'enrôlements d'un jeton tient sous des enrôlements simultanés (CFG-59, CFG-60). Un poste renommé est à réenrôler.

- **Découverte, hyperviseurs** : un hôte dont le certificat a été validé par l'autorité n'accepte plus ensuite de certificat non validé sans l'accord de l'Admin ; le nom DNS d'une API se retient jusqu'à 255 caractères (CFG-54). Migration de schéma additive.

- **Conteneurs** : `api`, `features` et `mcp` tournent sans droits root, sans capacité et en lecture seule sauf `/tmp` ; l'image de l'interface installe les versions verrouillées. Un fichier monté dans l'API doit être lisible de l'utilisateur 1654.

- **Commentaires** : le demandeur devenu responsable lit les notes de travail si un autre que lui l'a désigné (SOC-24) ; le journal d'audit trace un changement de compte responsable sous un même nom affiché.

- **Catalogue des services** : la fiche d'un service, partagée avec toute l'organisation, ne cite plus que les SLA des périmètres de l'utilisateur (PER-05).

- **Historique** : une ligne de lien ou de relation vers un enregistrement d'un autre périmètre le cite « Enregistrement d'un autre périmètre », sans sa référence (SOC-20, PER-08).
- **Changements** : le refus d'autoriser un changement en conflit de calendrier compte un changement d'un autre périmètre sans le nommer (CHG-22, PER-08).

- **CMDB** : sur la fiche d'un CI, une relation vers un CI d'un autre périmètre est citée « CI d'un autre périmètre », sans référence, titre ni lien, et ne se retire pas, comme sur la carte (PER-08, CAR-08).

- **Tableau de bord** : la période va d'un jour à deux ans ; une période inversée, plus longue ou hors des années 2000 à 2100 répond 400 avec le motif (REP-09).

- **Pièces jointes** : `docker-compose.yml` fournit [Sompitra 0.1.2](https://github.com/tafarina-project/sompitra/releases/tag/v0.1.2). Des clients muets ou lents ne bloquent plus le stockage, une demande qu'il ne sait pas honorer est refusée au lieu d'être mal servie, et les fichiers déposés sont réservés au compte du service et à root (SOC-25).

### Mise à jour

- **Avant de commencer** : sauvegarder la base. La mise à jour se fait directement depuis la 1.5.0 ou la 1.4.0 ; depuis la 1.4.0, suivre aussi les consignes de la 1.5.0 ci-dessous.

- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou `TAFARINA_VERSION=v1.5.1` pour figer cette version. La base se migre au premier démarrage : une colonne s'élargit, rien ne se perd.

- **Fichier compose** : prendre le nouveau `docker-compose.yml`, qui met `api`, `features` et `mcp` en lecture seule et sans capacité. Qui tient sa propre copie peut la garder : les images fonctionnent aussi sans ces réglages, sauf la commande `ping` de la découverte, qui demande `net.ipv4.ping_group_range` ; sans elle, le balayage se contente du sondage TCP.

- **Fichier monté dans l'API** (autorité de l'annuaire, par exemple) : il doit être lisible de l'utilisateur 1654 (`chmod 644`), sinon la connexion répond « Annuaire injoignable ».

- **Agents d'inventaire** : rien à réinstaller ; la version 1.4.1 de l'agent reste la dernière, même si la page des agents la signale comme antérieure. Un poste renommé depuis son enrôlement est à réenrôler ; d'ici là, son rapport attend un gestionnaire, « En conflit ».

- **Appels directs à l'API** : une période de plus de deux ans, inversée ou hors des années 2000 à 2100 répond désormais 400 au tableau de bord.

- **Profil `pieces-jointes`** : `docker compose --profile pieces-jointes up -d sompitra` après avoir pris le nouveau `docker-compose.yml` ; même volume, mêmes réglages. Une sauvegarde du volume lancée avec un autre compte que root ou 10001 ne lit plus les nouveaux fichiers.

## [1.5.0] — 2026-12-29

Le poste de pilotage de la capacité de reconstruction se complète : ce qui est prouvé, les périmètres
exercés en crise, les constats d'exercice sans suite et les suites en retard. La console des
gestionnaires relance les améliorations dont l'échéance est passée. Pour les pièces jointes,
`docker-compose.yml` fournit désormais [Sompitra](https://github.com/tafarina-project/sompitra) à la
place de Garage ([ADR-0035](docs/decisions/adr-0035-sompitra-stockage-des-pieces-jointes.md)) :
**une installation qui se sert du Garage fourni copie ses fichiers avant de changer de version**.
Aucune migration de la base. Images
`ghcr.io/tafarina-project/tafarina-{api,web,features,mcp,annuaire-demo}:v1.5.0` et `latest`.

**Réserves** : Sompitra en est à sa première version ; il a tenu les arrêts brutaux du processus, une
vraie coupure de courant n'a pas été essayée ; les scores NIS 2 déclarés sont rendus par l'API, la
page ne les affiche pas encore ; les installateurs de l'agent d'inventaire 1.4.1 n'ont pas été
essayés sur un poste Windows réel ; les réserves de la 1.4.0 demeurent.

### Ajouté

- **Amélioration continue** : la console des gestionnaires montre dans « Relances » les améliorations En cours dont l'échéance est passée, de la plus ancienne échéance à la plus récente, chacune vers sa fiche (CSI-21).

- **Continuité des services** : le poste de pilotage de la capacité de reconstruction montre les constats d'exercice sans suite, chaque exercice qui en porte vers sa fiche, et les suites en retard, chaque amélioration vers la sienne (SCM-30, SCM-07).

- **Continuité des services** : la lecture du poste de pilotage de la capacité de reconstruction (`GET /api/continuity/capacity`) rend le déclaré : pour chaque périmètre, sa dernière évaluation NIS 2 validée et les scores de ses thématiques de continuité, de crise et d'exercices (SCM-30, NIS-10). La page ne l'affiche pas encore.

- **Continuité des services** : le poste de pilotage de la capacité de reconstruction montre les périmètres exercés en crise depuis 12 mois sur ceux de son champ, et chacun des autres, avec la date de sa dernière Crise, vers son programme annuel (SCM-30, SCM-21).

- **Continuité des services** : le poste de pilotage de la capacité de reconstruction montre les preuves de son champ : les services éprouvés depuis 12 mois sur ceux qui ont un RTO cible, ceux dont l'épreuve a tenu le RTO cible, et ceux dont la preuve est à confirmer, chacun vers sa fiche (SCM-30, SCM-37).

### Modifié

- **Construction de l'API** : l'avertissement CS0618 de la validation LDAPS est levé ; l'autorité de l'annuaire passe par les options de connexion de la bibliothèque LDAP, sans changement de ce qui est accepté.

- **Pièces jointes** : `docker-compose.yml` fournit [Sompitra](https://github.com/tafarina-project/sompitra) à la place de Garage (profil `pieces-jointes`). Il se met en service avec une seule clé secrète. Tout autre stockage compatible S3 reste possible (ADR-0035).

- **Projets** : les statuts des registres (phases, jalons, livrables, risques, incidents projet) s'affichent par le composant commun des statuts, avec les mêmes couleurs qu'avant.

- **Construction de l'API** : deux avertissements levés (CS0108 et CS8604), sans changement de comportement ni de réponse.

- **Documentation** : un journal et deux commentaires de test ne citent plus de nom interne à l'équipe.

### Corrigé

- **Continuité des services** : au poste de pilotage de la capacité de reconstruction, une suite en retard dont l'amélioration est dans un périmètre que le lecteur ne voit pas est comptée sans être nommée, ni datée, ni reliée à sa fiche, comme les autres listes entre périmètres (SCM-30, PER-08).

- **Documentation** : le README et la page Sécurité renvoient au dépôt tafarina-agents pour les archives de l'agent d'inventaire, leurs sommes et leur attestation de provenance, que les versions de Tafarina ne portent plus depuis la 1.4.0.

### Mise à jour

- **Avant de commencer** : sauvegarder la base. La mise à jour se fait directement depuis la 1.4.0 ; une installation plus ancienne suit d'abord le [guide de la 1.4.0](docs/reference/exploitation.md#mise-à-jour-dune-installation-s-aloha-vers-tafarina-140).

- **Une installation qui se sert du Garage fourni** doit copier ses fichiers avant de changer de version : [exploitation, § Pièces jointes et courriels](docs/reference/exploitation.md#pièces-jointes-et-courriels). Celle qui a son propre stockage S3 n'a rien à faire.

- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou `TAFARINA_VERSION=v1.5.0` pour figer cette version.

- **Fichier compose** : le service `garage`, ses volumes et `GARAGE_RPC_SECRET` laissent la place au service `sompitra`, au volume `pieces-jointes` et à `SOMPITRA_SECRET_KEY`. Rien à fournir sans le profil `pieces-jointes`. Qui tient sa propre copie du fichier et garde Garage n'a rien à changer.

- **Base** : aucune migration.

- **Agent d'inventaire** : un agent déjà installé continue de rapporter. La version 1.4.1, réécrite en Rust, est dans [tafarina-agents](https://github.com/tafarina-project/tafarina-agents/releases) ; rien ne presse.

## [1.4.0] — 2026-12-28

S-Aloha devient **Tafarina** (« qui s'est relevé », en malgache ;
[ADR-0033](docs/decisions/adr-0033-s-aloha-devient-tafarina.md)). Le nom, l'emblème et le menu
changent ; les fonctions restent celles de la 1.3.0, avec la courbe de rétablissement d'un exercice et
les opérations en cours au poste de pilotage. Tous les identifiants techniques sont renommés :
les fonctions demeurent, seule l'appellation change, mais une installation existante ne la
reprend pas telle quelle. **Elle suit le
[guide de mise à jour](docs/reference/exploitation.md#mise-à-jour-dune-installation-s-aloha-vers-tafarina-140)
avant de reprendre la nouvelle configuration**, faute de quoi elle ne retrouve ni sa base ni ses
utilisateurs. Aucune migration de la base. Images
`ghcr.io/tafarina-project/tafarina-{api,web,features,mcp,annuaire-demo}:v1.4.0` et `latest` ; celles de
`ghcr.io/chrraj7/s-aloha-*` s'arrêtent à la 1.3.0. L'agent d'inventaire a désormais son dépôt,
[tafarina-agents](https://github.com/tafarina-project/tafarina-agents).

**Réserves** : le guide de mise à jour a été suivi une fois, sur une installation d'essai tenue hors
du compose, par la voie « restaurer dans une base neuve » ; les autres voies (garder l'ancien projet
compose, garder l'ancienne chaîne de connexion, garder les anciens groupes) sont écrites et non
éprouvées ; la capture d'écran de la CMDB assistée montre encore l'ancien nom ; les installateurs de
l'agent d'inventaire, dans leur nouveau dépôt, n'ont pas été essayés sur un poste réel ; les
décisions, les archives et les sections antérieures de ce journal gardent le nom S-Aloha, qui était le
leur ; les réserves de la 1.3.0 demeurent.

### Ajouté

- **Administration › Santé** : l'index de recherche y dit ses enregistrements indexés sur attendus, « Dégradé » s'il en
  manque ; un index partiel, que la recherche ne signale pas, se voit ainsi (ADM-20, #824).

- **Continuité des services** : après une conduite, le rapport d'exercice imprimable porte la courbe de rétablissement — la part des services visés repris, pondérée par leur criticité, en heures depuis le départ (SCM-11, SCM-25).

- **Continuité des services** : le poste de pilotage de la capacité de reconstruction montre les opérations en cours, exercices et activations réelles, avec leur avancement, leurs services repris et leur reprise projetée ; chacune mène à sa fiche (SCM-30, SCM-25).

### Modifié

- **Documentation** : le README, la documentation de référence, le plan d'action et le site disent « Tafarina » et donnent les adresses de l'organisation `tafarina-project` (dépôts, site, signalement). Les identifiants techniques encore en service gardent leur nom dans les pages qui les décrivent.

- **Nom dans les courriels et les exports** : l'objet et le pied des courriels, l'auteur des entrées inscrites par le système, le dossier hors ligne, les noms des fichiers exportés et le serveur MCP disent « Tafarina ».

- **Nom** : le produit s'appelle Tafarina dans l'interface : titres, onglet, messages, noms des fichiers exportés, exemples de saisie ([ADR-0033](docs/decisions/adr-0033-s-aloha-devient-tafarina.md)). La page de connexion en donne le sens : « qui s'est relevé », tomber arrive, se relever se prépare.
- **Emblème** : un mur que traverse une coche, sur un socle en L retourné, à la place du « S » hexagonal ; nouveau favicon ; les repères de section sont des carrés droits.
- **Code source** : le lien de l'interface mène à `tafarina-project/tafarina`.

- **Menu** : le rail suit l'ordre Pilotage, Reconstruction, Cartographie, Conformité, Pratiques, Projets, Assistance, Réglages. **Reconstruction** réunit l'ordre de reconstruction (la page « Résilience »), les exercices, le programme annuel, la préparation et le dossier hors ligne ; **Cartographie** réunit la carte, le catalogue des services, le registre des CI, l'inventaire, le sas et la CMDB assistée. Leurs pages s'ouvrent directement, sans passer par le nom d'une pratique. Les adresses ne changent pas.
- **Pilotage** : la capacité de reconstruction vient juste après la console.

- **Contribuer** : issues, pull requests et commits s'écrivent en français.

- **API** : un registre lu sans `page` rend au plus 1 000 lignes, du plus récent au plus ancien, avec le total dans l'en-tête `X-Total-Count` ; pour tout lire, paginer (`page`, `size`) (SOC-11).

### Corrigé

- **Demandes** : l'incident né de la requalification d'une demande a pour utilisateur affecté son bénéficiaire (le demandeur par défaut), notifié de sa résolution (REQ-12, INC-05).

- **Continuité** : les filtres des priorités de la capacité de reconstruction se tiennent côte à côte, et la colonne Service y garde de quoi lire son nom ; en 1 024 px, la matrice par criticité et par niveau et le tableau de la préparation tiennent dans leur carte ; le détail par vague de la carte « Étapes faites » ne laisse plus un compte seul à la ligne ; une reprise projetée un autre jour porte sa date ; le dossier hors ligne à imprimer écrit ses durées « 1 h », comme le plan d'exécution (#801).

- **Projets** : un gestionnaire, ou l'Admin, qui pilote un projet ne le valide plus lui-même ; un autre gestionnaire du périmètre, ou l'Admin, le passe « En cours » (PRJ-08).

- **Journal** : l'API n'écrit plus chaque commande SQL au niveau Information (catégorie `Microsoft.EntityFrameworkCore.Database.Command` à `Warning`) ; une indexation en écrivait des dizaines par seconde. Une commande en erreur reste écrite (#824).

- **Accessibilité** : un lien « Aller au contenu », premier arrêt de la tabulation sur toutes les pages, mène directement au contenu ; dans la Conduite d'un exercice, le formulaire de reprise d'un service prend le foyer à son ouverture et le rend au bouton à sa fermeture (#827).

- **Impression** : une page imprimée ne garde ni boutons, ni onglets, ni lien « Aller au contenu », et une fiche perd son lien de retour et ses règles de la pratique ; le plan d'exécution d'un exercice imprimé est une feuille de conduite, avec trois colonnes vides « Début », « Fin », « Issue » à remplir à la main (#828).

- **Continuité** : quand la reprise d'un service est à quatre yeux, l'organisateur d'un exercice ne se voit plus offrir « Prononcer la reprise », refusé seulement après la saisie ; la conduite lui dit que la reprise se prononce par un autre, et « Non repris » lui reste (#829).

- **Continuité** : la preuve de la résilience jointe à une exigence NIS 2 accorde ses nombres (« 1 service cartographié », « 12 points prêts ») et dit l'âge du dossier hors ligne comme les pages (« produit hier », « il y a 12 jours ») ; une preuve déjà jointe garde son texte (#829).

- **Configuration et continuité** : la liste de continuité des services (Configuration › Résilience) et le relevé des durées estimées d'un exercice calculent le plan de reconstruction un service après l'autre : sur une grande CMDB, ils ne gardent plus en mémoire les cartes et les plans de tous les services à la fois (CAR-13, CAR-18).

- **Résilience et continuité** : la détection des CI appartenant à un cycle de dépendances (CAR-16, SCM-12) se fait en temps linéaire (composantes fortement connexes) au lieu d'un parcours par CI restant : sur une très grande carte cyclique, le calcul du plan de reconstruction et du plan d'exécution n'est plus quadratique.

- **Reporting** : l'onglet Configuration calcule les indicateurs de la résilience sur une seule lecture de la CMDB : sur une grande CMDB, il répond plus vite et demande moins de mémoire (CAR-20).

- **Console** : chaque liste se compte et se coupe en base ; demandée entière (« Voir les N »), une liste s'arrête à
  1 000 lignes et le dit (« Les 1 000 premières sur N »), et la réponse de l'API porte ses totaux (#823).

- **Impression** : un long tableau se coupe entre deux lignes, son en-tête répété, au lieu de partir en entier à la
  feuille suivante ; le dossier hors ligne de la continuité ne laisse plus de feuilles presque blanches et écrit
  « RTO cible : — » sans unité quand la cible manque (#828).

- **Recherche** : la reconstruction de l'index (Administration › Index de recherche) ne le vide plus d'abord ; chaque enregistrement y est remplacé à son tour, et la recherche reste complète pendant toute la reconstruction (RAG-08, #824).

- **Recherche** : une indexation interrompue par un redémarrage reprend au démarrage suivant ; l'index se complète des
  articles, problèmes et incidents éligibles qui n'y sont pas, au lieu de rester partiel (RAG-03, #824).

- **Rédaction assistée** : activée sans la CMDB assistée, elle rédige ses brouillons ; le conteneur des fonctionnalités optionnelles lit de nouveau les réglages du modèle de langage et remet la trace de ses appels (OPT-23, #834).

- **Continuité** : une étape de plan d'exercice suit le déplacement de son CI vers un autre périmètre ; le plan d'exécution, la feuille de conduite et les entrées du journal écrites ensuite la nomment alors « un CI d'un autre périmètre » (SCM-12, PER-07).

- **Continuité** : les entrées que S-Aloha inscrit au journal d'une opération (étape lancée avant ses prérequis, étape En échec) nomment une étape de CI d'un autre périmètre « un CI d'un autre périmètre », comme le plan d'exécution (SCM-13).

- **Continuité** : la notification « Étape confiée » nomme une étape de CI d'un autre périmètre « un CI d'un autre périmètre », comme le plan d'exécution et la notification « Étape en échec » (SCM-23).

- **Reporting et continuité** : l'onglet Continuité, le poste de pilotage de la capacité de reconstruction et son relevé hebdomadaire calculent la préparation des services un service après l'autre : sur une grande CMDB, ils ne gardent plus en mémoire les cartes de tous les services à la fois (SCM-33, SCM-34).

### Mise à jour

- **Agent d'inventaire** : il a son propre dépôt, [tafarina-agents](https://github.com/tafarina-project/tafarina-agents). Son code, ses installateurs et ses archives y sont publiés ; les versions de Tafarina ne les portent plus parmi leurs fichiers. Le serveur ne change pas : un agent déjà installé continue de rapporter.

- **Code** : les projets, les dossiers et les espaces de noms `SAloha.*` deviennent `Tafarina.*` (`backend/Tafarina.Api.csproj`, `features/Tafarina.Features`, `features/Tafarina.Mcp`, `tests/Tafarina.*.Tests`). Sans effet sur une installation par les images. Qui lance l'API par sa bibliothèque écrit désormais `dotnet Tafarina.Api.dll --migrate` ; qui construit depuis les sources adapte ses chemins.

- **Configuration renommée** : le projet compose (`tafarina`), la base et son utilisateur (`tafarina`), les groupes d'annuaire par défaut (`GRP-TAFARINA-*`), le compte de service (`svc-tafarina`), le domaine de démonstration (`TAFARINA.LAN`), les variables `TAFARINA_VERSION`, `TAFARINA_HOST` et `TAFARINA_TLS`, la source des traces et des mesures. **Une installation existante ne retrouve ni sa base ni ses utilisateurs si elle reprend la nouvelle configuration telle quelle** : suivre [le guide de migration](docs/reference/exploitation.md#mise-à-jour-dune-installation-s-aloha-vers-tafarina-140), après une sauvegarde de la base.
- **Variables** : `S_ALOHA_VERSION`, `S_ALOHA_HOST` et `S_ALOHA_TLS` restent lues quand les nouvelles sont absentes.

- **En-têtes** : `X-S-Aloha`, `X-S-Aloha-Proposal` et `X-S-Aloha-Suggestions` deviennent `X-Tafarina`, `X-Tafarina-Proposal` et `X-Tafarina-Suggestions`. Un script qui écrit dans l'API avec le cookie de session doit envoyer `X-Tafarina: 1` ; l'ancien en-tête reçoit 403.
- **Session** : le cookie s'appelle `tafarina_session` et l'émetteur par défaut des jetons est `Tafarina`. Les sessions ouvertes expirent à la mise à jour : chacun se reconnecte. Une installation qui fixe `Jwt:Issuer` ou `Jwt:Audience` garde ses valeurs.
- **Navigateur** : le thème, le panneau replié, les épinglés et les récents sont repris des anciennes clés au premier chargement.
- **Serveur MCP** : la clé proposée pour la configuration d'un assistant est `tafarina` ; une configuration existante sous `s-aloha` continue de fonctionner.
- **Découverte** : les sondes HTTP s'annoncent `Tafarina-Discovery` ; une règle de pare-feu ou de détection qui nomme `S-Aloha-Discovery` est à adapter.

- **Images** : elles sont publiées sous `ghcr.io/tafarina-project/tafarina-*`, et les fichiers compose les lisent sous ce nom. Celles de `ghcr.io/chrraj7/s-aloha-*` s'arrêtent à la 1.3.0, et leur `edge` à l'état de `main` du 2026-12-28 : une installation qui garde l'ancien nom ne reçoit plus rien.

## [1.3.0] — 2026-12-22

Gestion de la continuité des services (F20) : S-Aloha dit si l'organisation saurait reconstruire son
système d'information, et l'aide à le prouver. Un niveau de préparation par service et un indice de
capacité de reconstruction, calculés sur la CMDB ; des exercices de reprise et de crise, planifiés
sur l'année et conduits en direct ; l'activation réelle depuis un incident majeur ; la préparation à
froid et le dossier de reconstruction hors ligne ; la preuve NIS 2 enrichie. Le mode démonstration
charge un scénario de continuité. Quatorze migrations de la base, toutes additives. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.3.0` et `latest` ; archives de
l'agent d'inventaire jointes à la release, son code inchangé.

**Réserves** : les pages de la continuité ont été relues dans un navigateur piloté, pas au seul
clavier ni au lecteur d'écran, et l'impression n'a été vue que sur capture ; la reprise à quatre yeux
et la preuve NIS 2 jointe à une exigence n'ont pas été éprouvées à l'écran ; les trois brouillons
assistés d'un exercice ne sont pas calibrés sur un modèle exécutable dans le SI et restent non
proposés par défaut (SCM-51), comme la rédaction assistée (RED-12) ; cinq défauts mineurs d'affichage
sont connus (#801, #802) ; l'analyse d'impact sur l'activité, la gestion stratégique d'une crise et
la description des sauvegardes sont hors périmètre ; pas de démonstration en ligne ; l'interface
n'existe qu'en français.


### Ajouté

- **Mode démonstration** : la continuité des services est chargée avec le reste. L'accès distant est éprouvé par un exercice clos, la messagerie ne tient pas son objectif et un exercice préparé attend d'être démarré ; un objectif de l'indice, onze points de préparation tenus, le dossier hors ligne produit et la preuve jointe à l'évaluation NIS 2. L'indice de capacité de reconstruction chargé est de 58 sur 100.

- **Continuité des services** : un gestionnaire fixe l'objectif de son périmètre, un indice de capacité de reconstruction visé (1 à 100) et une échéance, par `PUT /api/continuity/capacity/target`, et le retire par `DELETE` ; `GET /api/continuity/capacity` rend l'objectif du périmètre avec son écart, atteint ou en retard (SCM-35). Migration `ReconstructionCapacityTargets`, additive.

- **Continuité des services** : tableau des services En service d'un périmètre, avec leur niveau de préparation et ce qui leur manque, filtré par criticité et par niveau, et son export CSV, par `GET /api/continuity/capacity/services` (gestionnaires, sur leurs périmètres) (SCM-31, API).

- **Continuité des services** : chaque service porte le gain d'indice de son prochain niveau, et une simulation donne l'indice qu'on obtiendrait en portant un ou plusieurs services à un niveau choisi, avec l'écart à l'objectif, sans rien enregistrer, par `POST /api/continuity/capacity/simulation` (gestionnaires, sur leurs périmètres) (SCM-36, API).

- **Pilotage › Capacité de reconstruction** : le poste de pilotage des gestionnaires. L'indice de capacité de reconstruction, sa formule et son objectif, que le gestionnaire d'un périmètre fixe, modifie ou retire ; la répartition des services par niveau et par criticité ; les priorités, avec ce qui manque à chaque service et le gain d'indice de son prochain niveau, filtrées par criticité et par niveau et exportées en CSV ; une simulation, qui porte un ou plusieurs services à un autre niveau sans rien enregistrer. La page se relit toutes les 60 secondes tant qu'elle est à l'écran, donne l'heure de la dernière lecture et dit quand le serveur ne répond plus (SCM-26, SCM-30, SCM-31, SCM-35, SCM-36).

- **Continuité des services** : relevé hebdomadaire de la capacité de reconstruction. Chaque lundi, à l'heure de l'organisation, une tâche de fond fige le niveau de chaque service En service ; les relevés ne se modifient pas. `GET /api/continuity/capacity/history` rend l'évolution sur 1 à 60 mois : l'indice de chaque semaine, recalculé depuis les relevés, la répartition par niveau, le niveau de chaque service et l'écart avec le relevé d'au moins trois mois plus tôt (SCM-32, API). Migration `ReconstructionCapacitySnapshots`, additive ; réglage `Continuity:SnapshotIntervalMinutes` ; la tâche se suit dans Administration › Santé.

- **Pilotage › Capacité de reconstruction** : « Évolution sur 12 mois ». La courbe de l'indice relevé chaque lundi, face à son objectif ; l'écart avec le relevé d'il y a trois mois ; la répartition des services par niveau au premier relevé, à celui d'il y a trois mois et au dernier ; les niveaux successifs de chaque service et sa variation (SCM-32).

- **Continuité des services** : registre et fiche des exercices de reprise et de crise, par `/api/continuity-exercises` (référence `EXE-AAAA-NNNN`). Un gestionnaire du périmètre planifie un exercice, avec son type, son format, la nature de son scénario, sa date prévue, ses services visés et ses participants ; il le prépare (scénario, objectifs, au moins un participant) ou l'annule avec un motif ; l'Admin le supprime. L'exercice se lit de qui voit son périmètre (SCM-01 à SCM-04, SCM-09, API). Migration `ContinuityExercises`, additive.

- **Continuité des services** : plan d'exécution d'une Reprise à un format mesuré, dressé depuis les cartes de ses services visés par `POST /api/continuity-exercises/{id}/plan`. Une étape par CI, chaque CI une fois, en vagues selon l'ordre de reconstruction, avec la durée prévue, la procédure et le site de secours de sa fiche ; l'organisateur désigne les intervenants, écarte des étapes du champ avec un motif et ajoute des actions libres. La feuille de conduite s'exporte en CSV. Une Reprise mesurée ne se prépare pas sans son plan (SCM-03, SCM-12, API). Migration `ExerciseSteps`, additive.

- **Continuité des services** : réalisation d'un exercice sans conduite, par `POST /api/continuity-exercises/{id}/realization` : date, durée, résultat et présences ; à un format mesuré, le temps de reprise mesuré et la perte de données de chaque service visé, et l'issue de chaque étape du plan. Chaque étape Faite ou En échec enregistre un test de restauration du CI, Réussi ou Échoué, qui cite l'exercice ; sans le droit de l'enregistrer sur un CI, l'étape le signale. Un exercice Sur table ne porte aucune mesure (SCM-05, SCM-06, API). Migration `ExerciseRealization`, additive.

- **Continuité des services** : constats d'un exercice, par `/api/continuity-exercises/{id}/findings`. Un participant, l'organisateur ou un gestionnaire du périmètre en ajoute ; chaque constat reçoit une suite : une amélioration proposée au registre d'amélioration continue (source « Exercice », l'exercice relié comme origine), un problème ou un changement existants, ou son acceptation, avec un motif, s'il est Mineur. `POST …/closure` clôt un exercice Réalisé : retour d'expérience exigé, une suite à chaque constat, aucun constat Majeur accepté ; l'exercice est alors figé (SCM-04, SCM-07, SCM-08, API). Migration `ExerciseFindings`, additive.

- **Pratiques › Continuité** : le registre et la fiche des exercices de reprise et de crise. Un gestionnaire planifie un exercice (type, format, nature du scénario, date prévue, services visés), désigne ses participants dans l'annuaire, le déclare préparé ou l'annule avec un motif ; l'exercice se crée aussi depuis « Créer » (SCM-01 à SCM-04, SCM-09). Les notifications et les liens vers un exercice mènent à sa fiche.

- **Pratiques › Continuité**, fiche d'un exercice : trois onglets. **Plan d'exécution**, pour une Reprise à un format mesuré : dresser et redresser le plan depuis la cartographie, désigner les intervenants, écarter une étape du champ avec un motif, ajouter des actions libres, exporter la feuille de conduite. **Réalisation** : enregistrer la réalisation d'un exercice préparé (date, durée, résultat, présences, mesures par service et issue de chaque étape), puis en lire le compte rendu. **Constats et clôture** : ajouter un constat, lui donner sa suite (proposer une amélioration, relier un problème ou un changement, accepter un constat Mineur), clore avec le retour d'expérience (SCM-05, SCM-07, SCM-08, SCM-12).

- **Pratiques › Continuité › Programme annuel** : les exercices de l'année par date prévue, avec ceux qui sont réalisés, annulés ou en retard, le taux de réalisation et le taux de participation ; la dernière Reprise de chaque service au RTO cible, la dernière Crise de chaque périmètre, les natures de scénario jouées depuis 36 mois et celles qui ne l'ont jamais été ; choix de l'année et du périmètre, export CSV. Par `GET /api/continuity-exercises/programme` (SCM-10).

- **Pratiques › Continuité** : le rapport d'exercice, à imprimer depuis la fiche. Il réunit le scénario et les objectifs, les participants et leur présence, les services visés avec leur temps de reprise mesuré et l'écart au RTO cible, le plan d'exécution et l'issue de chaque étape, les constats et leurs suites, le retour d'expérience. Le registre des exercices s'exporte en CSV, avec ses filtres, par `GET /api/continuity-exercises/export` (SCM-11).

- **Continuité des services** : conduite en direct d'une opération, côté API. `POST /api/continuity-exercises/{id}/start` démarre un exercice préparé et fixe son instant de départ ; chaque étape se lance, se termine ou échoue par sa propre requête (`…/steps/{stepId}/start`, `finish`, `fail`), par son intervenant, l'organisateur ou un gestionnaire ; une étape en échec se reprend, une étape lancée avant ses prérequis est acceptée et signalée, un CI absent du plan s'ajoute comme dépendance découverte. Le journal de l'opération (`…/log`) reçoit les entrées des participants et celles que S-Aloha inscrit de lui-même (SCM-13, SCM-15). Migration `ExerciseConduct`, additive.

- **Continuité des services** : la reprise d'un service visé se prononce pendant l'opération, par son responsable ou un gestionnaire de son périmètre (`POST …/services/{serviceId}/recovery`) : S-Aloha en tire le temps de reprise mesuré, la remise en état et le temps de validation, la dit complète ou partielle ; un service qu'on renonce à reprendre est marqué non repris, avec un motif. `POST …/finish` termine l'opération : date et durée de réalisation, résultat, tests de restauration datés de la fin de chaque étape. Une opération menée sur le papier se reporte après coup : T0, instants et issue des étapes, reprises et entrées du journal, chacun marqué « saisi après coup » (SCM-14, SCM-17, SCM-18). Migration `ExerciseOperation`, additive.

- **Continuité des services** : le tableau de conduite d'une opération, par `GET /api/continuity-exercises/{id}/conduct` : avancement par vague, étapes prêtes, en cours, en retard et en échec ; pour chaque service visé, le temps écoulé, la reprise projetée par la plus longue chaîne de durées restantes, et son état (tenable, en risque, dépassé, à valider, repris, non repris) ; la courbe de rétablissement et les dernières entrées du journal (SCM-25).
- **Continuité des services** : l'activation réelle. Devant un incident majeur, un gestionnaire de son périmètre ouvre une Reprise au format « Activation réelle » par `POST /api/incidents/{id}/activation` : En cours d'emblée, reliée à l'incident, elle vise son service et part de sa création, son plan dressé ; une seule En cours par incident (SCM-16). Migration `ExerciseActivation`, additive.

- **Pratiques › Continuité**, fiche d'un exercice : l'onglet **Conduite**. Démarrer l'opération ; lancer, terminer ou dire en échec chaque étape, reprendre une étape en échec ; prononcer la reprise d'un service ou y renoncer ; ajouter une action ou une dépendance découverte ; tenir le journal ; terminer avec le résultat. Le tableau de conduite (avancement, étapes prêtes, en cours, en retard, en échec, reprise projetée et état de chaque service) se relit toutes les 15 secondes tant que la page est à l'écran, et dit quand le serveur ne répond plus. Une opération menée sur le papier s'y reporte après coup (SCM-13 à SCM-18, SCM-25, SCM-26).
- **Incidents** : « Ouvrir une activation réelle » sur la fiche d'un incident majeur, pour les gestionnaires de son périmètre ; l'activation s'ouvre sur sa conduite (SCM-16).
- **Rapport d'exercice** : après une conduite, qui a prononcé chaque reprise et à quel titre, le temps de validation et le journal de l'opération (SCM-11).

- **Réglages › Paramétrage › Continuité** (Admin) : l'écart au-delà duquel une durée mesurée est à revoir (25 % proposé), le délai du retour d'expérience (30 jours), l'âge du dossier hors ligne avant relance (90 jours), la criticité à partir de laquelle un service exige une épreuve (Élevée), et la reprise d'un service à quatre yeux ; chaque changement est au journal d'audit (SCM-27).
- **Continuité des services** : à quatre yeux, l'organisateur d'un exercice ne prononce plus lui-même la reprise d'un service (SCM-14). À la fin d'une opération, une étape faite loin de sa durée prévue s'affiche « à revoir » sur la fiche de reconstruction du CI : qui peut modifier le CI retient la durée mesurée, ou l'écarte (SCM-17). Les écarts mesurés d'un service visé se lisent sur l'exercice et dans son rapport : temps de reprise au-delà du RTO cible, perte de données au-delà du RPO cible, estimation à revoir (SCM-20). Migration `ContinuitySettings`, additive.

- **Continuité des services** : le niveau 5, « Éprouvé ». Un service l'atteint par sa dernière épreuve — une reprise réalisée à un format mesuré, de moins de 12 mois, complète, dans le RTO et le RPO cibles ; une épreuve plus récente hors cible le lui retire. L'indice de capacité de reconstruction en tient compte (SCM-34).
- **Niveaux de service**, fiche d'un service : l'encadré **Continuité** — niveau de préparation et ce qui manque, dernière épreuve et ses écarts. Quand un changement a été mis en œuvre sur un CI de sa carte, ou qu'un incident majeur l'a touché depuis l'épreuve, la preuve est « à confirmer » : un gestionnaire du périmètre du service atteste « preuve maintenue », avec un motif (SCM-20, SCM-37).
- **Pilotage › Capacité de reconstruction** : la dernière épreuve de chaque service, son temps de reprise mesuré, ses écarts et la preuve à confirmer, au tableau des priorités et dans son export (SCM-31). Migration `ProofConfirmations`, additive.

- **Ma console**, continuité des services. **Urgent** (gestionnaires) : les activations réelles en cours et les opérations dont un service est en risque ou a dépassé son RTO cible. **Mon travail** : mes étapes d'une opération en cours, mes exercices à préparer (à 7 jours ou moins) ou en retard, les retours d'expérience attendus, mes services à exercer ou à la preuve à confirmer, les durées de reconstruction à revoir de mes CI. **Relances** (gestionnaires) : les services sans Reprise depuis 12 mois — ou exercés seulement Sur table quand leur criticité exige une épreuve —, les périmètres sans exercice de crise, les exercices et retours d'expérience en retard, les preuves à confirmer (SCM-21, SCM-22, SCM-37).

- **Continuité des services**, notifications. Aux participants : exercice préparé, exercice à 7 jours ou moins, départ et fin de l'opération. À l'intervenant : l'étape qui lui est confiée. À l'organisateur et aux gestionnaires du périmètre : étape en échec, reprise d'un service projetée au-delà de son RTO cible. Au responsable d'un service et aux gestionnaires de son périmètre : service remis en état, reprise à prononcer ; service repris. À l'organisateur : exercice en retard, retour d'expérience en retard. Au responsable d'un service : service à exercer, preuve à confirmer (SCM-23, SCM-37).

- **Reporting**, onglet **Continuité** (gestionnaires) : indice de capacité de reconstruction et services par niveau, réalisation du programme de l'année, couverture des services à 12 mois, objectifs de reprise tenus et marge de reprise, temps de validation, dépendances découvertes, durées révisées, délai du retour d'expérience, constats suivis, participation ; export CSV (SCM-33).
- **Conformité NIS 2**, « Joindre l'état de la résilience » : la preuve porte aussi l'indice de capacité de reconstruction, les services par niveau, les Reprises et les Crises réalisées depuis 12 mois, les services éprouvés, les preuves à confirmer, les constats sans suite et les suites en retard (SCM-24).

- **Réglages › Paramétrage › Continuité** : les **points de préparation**, ce qui se prépare à froid pour reconstruire. S-Aloha embarque la structure des 27 points du guide de l'ANSSI *Préparer la remédiation* (référence, thème, intitulé), sans son texte, et nomme sa source. L'Admin rédige les descriptions de l'organisation, ajoute des points, en renomme, en désactive et dit lesquels sont sensibles (SCM-40). Migration `PreparationPoints`, additive.

- **Continuité des services** : l'**état de préparation**, par l'API. Tenu une fois pour l'organisation, ou par les périmètres que l'Admin désigne ; les autres suivent celui de l'organisation. Chaque point est À faire, Prêt ou Sans objet avec un motif ; un point Prêt a un responsable et une preuve — des articles de connaissance Publiés, ou une mention lue des seuls gestionnaires, seule admise pour un point sensible. Il se revoit tous les 12 mois, et passe « À revoir » quand ses articles sont archivés ou en revue échue (SCM-41). Migration `PreparationStates`, additive.

- **Pratiques › Continuité › Préparation** : l'état des points de préparation d'un périmètre, pour ses gestionnaires — taux de préparation, état de chaque point, responsable, preuve, date de revue. Les gestionnaires du périmètre qui tient l'état le tiennent : état, motif, responsable, articles de connaissance reliés par leur référence, mention. Un périmètre qui suit l'organisation lit son état, sans les mentions (SCM-41).
- **Réglages › Paramétrage › Continuité** : les périmètres qui tiennent leur propre état de préparation.
- **Ma console**, Relances : les points de préparation à revoir. **Pilotage › Capacité de reconstruction** : le taux de préparation du périmètre lu.

- **Pratiques › Continuité › Dossier hors ligne** : le dossier de reconstruction d'un périmètre, à garder hors du système d'information — plan de reconstruction de chaque service, texte des procédures, responsables et propriétaires, points de préparation. Un gestionnaire le télécharge en archive (CSV et textes) ou l'imprime ; chaque production est tracée, jamais le fichier. Au-delà de l'âge réglé (90 jours par défaut), il est relancé (SCM-42). Migration `OfflineKitExports`, additive.
- **Reporting**, onglet Continuité : l'indicateur Préparation — taux de préparation et âge du dossier hors ligne (SCM-33). **Conformité NIS 2** : la preuve de la résilience les porte aussi (SCM-24). **Pilotage › Capacité de reconstruction** : l'âge du dernier dossier.

- **Rédaction assistée**, côté API : trois tâches sur un exercice de continuité — scénario d'exercice (exercice Planifié), point de situation (opération En cours), retour d'expérience (exercice Réalisé) —, demandées par l'organisateur ou un gestionnaire du périmètre. Le brouillon, vu de son seul demandeur, s'accepte par les routes de la pratique : la modification de l'exercice, une entrée « Point de situation » au journal de l'opération, ou `PUT /api/continuity-exercises/{id}/feedback`. Non calibrées, ces tâches ne sont pas proposées par défaut (SCM-50, SCM-51, API).
- **Continuité des services** : le retour d'expérience d'un exercice Réalisé se rédige et s'enregistre avant la clôture, qui le reprend.

- **Rédaction assistée**, dans le conteneur : les trois brouillons d'un exercice de continuité se préparent — scénario, objectifs et chronologie des événements ; point de situation ; retour d'expérience en trois parties. Les personnes et les composants partent au modèle sous des jetons ; toute date, heure, durée, référence et tout nombre du brouillon doivent figurer dans les sources, sinon il est écarté et réessayé une fois (SCM-50, SCM-51, conteneur).

- **Pratiques › Continuité**, fiche d'un exercice : trois brouillons assistés, à la demande de qui mène l'exercice — « Préparer le scénario » sur un exercice planifié, « Préparer un point de situation » pendant une opération, « Préparer le retour d'expérience » avant la clôture. Le brouillon se relit, se retouche, puis s'accepte, se refait ou s'écarte. L'Admin propose ces tâches dans Administration › Fonctionnalités optionnelles › Rédaction assistée ; elles ne le sont pas par défaut (SCM-50, SCM-51).

- **Jeu d'essai des brouillons de la continuité** (SCM-51) : `demo/donnees/redaction-continuite.json`, 8 exercices fictifs par tâche — scénario, point de situation, retour d'expérience — avec les faits que chaque brouillon doit reprendre, et la mesure du calibrage sur un modèle réel, à lancer à la demande.

- **Serveur MCP** : un huitième outil de lecture, `reconstruction_capacity`, répond à « où en est la reconstruction ? » — l'indice de capacité de reconstruction et son objectif, le niveau de chaque service avec ce qui lui manque, les opérations en cours avec leur avancement et la reprise projetée de chaque service. Il lit ce que le titulaire du jeton gère (SCM-52).

- **Continuité des services** : niveau de préparation de chaque service En service, de 0 à 4, avec ce qui lui manque pour le suivant, et indice de capacité de reconstruction (0 à 100, à la formule donnée), niveau moyen pondéré, indice des services de criticité Élevée et répartition par niveau et par criticité, calculés sur la cartographie, par `GET /api/continuity/capacity` (gestionnaires, sur leurs périmètres) (SCM-34, SCM-35).

### Modifié

- **Mode démonstration** : chaque fiche de reconstruction qui a une procédure renvoie à sa propre procédure, cinq articles publiés ; jusqu'ici, toutes renvoyaient au premier article publié, sans rapport. Le pare-feu et la passerelle VPN se reconstruisent en 0,5 h et 1 h, au site de secours.

- **Pratiques › Continuité** : le registre s'intitule « Registre des exercices », comme son entrée de menu.

- **Pilotage › Capacité de reconstruction** : le tableau « Par criticité et par niveau » tient dans sa carte, ses colonnes titrées « Niv. 0 » à « Niv. 5 ».

- **Réalisation d'un exercice** : la présence de chaque participant est exigée, sans conduite comme à la fin d'une opération. Notée, elle ne se corrige plus, sauf par un administrateur, sur un exercice réalisé et pas encore clos, avec un motif gardé au journal d'audit.
- **Programme annuel** : le taux de participation se compte comme au reporting, participants présents sur participants désignés ; une présence non notée ne sort plus du calcul.

- **Conduite d'une opération** et **clôture d'un exercice** : « Terminer l'opération » et « Clore l'exercice » demandent une confirmation, comme « Démarrer l'opération ». La boîte rappelle ce que le geste fixe : la réalisation et ses mesures, ou l'exercice entier.

- **Administration › Fonctionnalités optionnelles** : la page passe en maître-détail. À gauche, la liste du prérequis (modèle de langage) et des fonctionnalités, chacune avec son état et ce qu'il reste à faire ; à droite, le panneau de l'élément ouvert, avec le bouton Activer ou Désactiver sur la ligne du titre et, pour une fonctionnalité activée, des onglets Vue d'ensemble, Réglages, Mesure et Détail technique (Jetons pour le serveur MCP). L'adresse porte l'élément ouvert ; « Désactivée » prend un badge neutre ; enregistrer le modèle de langage relit l'état des fonctionnalités.

- **Administration › Santé** : l'état général vient en tête et nomme les composants hors service ou dégradés ; les composants sont rangés par groupe (socle, services reliés, tâches de fond, fonctionnalités optionnelles), celui en défaut en premier ; la version déployée a sa carte ; une durée ne s'affiche que lorsqu'elle est mesurée (ADM-20, ADM-21).

### Corrigé

- **Notifications** : le panneau de la cloche se ferme par Échap ou par un clic ailleurs, et plus seulement par un second clic sur la cloche (SOC-21).

- **Pratiques › Continuité**, fiche d'un exercice clos ou annulé : les blocs d'informations n'offrent plus « Modifier », que l'API refusait ; la fiche dit qu'elle ne se modifie plus.
- **Plan d'exécution** : le champ de l'intervenant d'une étape porte un libellé court, qui ne se coupe plus.
- **Journal d'une opération** : l'entrée qui trace une correction du départ (T0) donne ses heures à l'heure de l'organisation, fuseau nommé, et non plus en UTC.
- **Rapport d'exercice** : un espace au-dessus de chaque titre de section ; le texte d'un constat, le nom d'un participant ou d'une étape ne s'écrivent plus en capitales.
- **Reporting**, onglet Continuité : « Objectifs de reprise tenus » et « Marge de reprise » comptent aussi une reprise enregistrée à une réalisation sans conduite, et plus seulement celles prononcées en conduite.
- **Conduite d'une opération** : la présence de chaque participant se note à la fin de l'opération, qui ne se termine pas sans elle ; jusqu'ici, une opération conduite laissait chacun sans présence, compté absent au reporting.
- **Réglages › Continuité** : qui n'est pas Admin lit les réglages sans formulaire à enregistrer.
- **Préparation** : le taux de préparation s'écrit avec une virgule (« 42,3 % »), comme au poste de pilotage. **Dossier hors ligne** : produit le jour même, il se dit « aujourd'hui », et non « il y a 0 jour(s) ».

- **Administration › Fonctionnalités optionnelles** : la rédaction assistée dit ce qu'elle fait, et le modèle de langage qu'elle s'en sert aussi (ses appels portent son nom dans les compteurs) ; une fonctionnalité activée dont le conteneur est perdu n'affiche plus « Rien » à faire (OPT-05) ; un bouton « Activer » indisponible dit pourquoi aux lecteurs d'écran, et les tableaux de mesure portent un nom ; la mesure du tri ne casse plus la page quand l'API ne rend aucune fenêtre.

- **Continuité des services** : un service qui repose sur exactement 500 CI, dont la carte est tronquée d'un nœud, est plafonné au niveau 2 comme la règle le veut ; il était classé comme si sa carte était entière (SCM-34, #744).

- **Fonctionnalités assistées** : le serveur d'un chemin réseau (`\\srv-fic-01\paie`) est envoyé au modèle sous un jeton d'hôte, puis rétabli ; le chemin n'est plus pris pour un compte `DOMAINE\nom`, qu'un brouillon d'article rendait par « l'utilisateur » (« le partage \l'utilisateur est plein ») (OPT-24, RED-08).

### Mise à jour

- **Avant de commencer** : sauvegarder la base. La mise à jour se fait directement depuis la 1.2.0.
- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou `S_ALOHA_VERSION=v1.3.0` pour figer cette version. Aucun service nouveau dans le compose, aucun réglage nouveau à fournir. Le fichier compose passe le service `embeddings` à `ollama/ollama:0.40.23` : le reprendre si le vôtre est une copie.
- **Quatorze migrations de la base**, appliquées au démarrage de l'API ou par `--migrate`. Elles n'ajoutent que des tables et des colonnes ; aucune donnée existante n'est transformée ni supprimée :
  - `ReconstructionCapacityTargets` (objectif de l'indice par périmètre) et `ReconstructionCapacitySnapshots` (relevé hebdomadaire) ;
  - `ContinuityExercises`, `ExerciseSteps`, `ExerciseRealization`, `ExerciseFindings` (exercices, services visés, participants, plan d'exécution, mesures, constats) ;
  - `ExerciseConduct`, `ExerciseOperation`, `ExerciseActivation` (conduite en direct, journal, reprise des services, lien à l'incident majeur) ;
  - `ContinuitySettings` (réglages de l'Admin) et `ProofConfirmations` (preuve à confirmer) ;
  - `PreparationPoints`, qui crée les vingt-sept points de préparation, `PreparationStates` et `OfflineKitExports` (productions du dossier hors ligne).
- **Rien à saisir pour commencer** : les niveaux et l'indice se calculent sur la cartographie en place. Un service sans RTO ni RPO cibles reste au niveau 1 : les fixer dans le catalogue des services.
- **Relevé hebdomadaire** : une tâche de fond fige chaque lundi, à l'heure de l'organisation, le niveau de chaque service. L'évolution de l'indice commence à ce premier relevé ; le passé ne se reconstitue pas.
- **Nouvelles notifications et relances** : exercices à préparer ou en retard, étapes confiées, services à exercer, points de préparation à revoir, dossier hors ligne trop ancien. Elles suivent les préférences de chacun.
- **Réglages de la continuité** (Réglages › Paramétrage › Continuité, Admin) : ils prennent leurs valeurs proposées — écart de durée à revoir 25 %, dossier hors ligne relancé à 90 jours, retour d'expérience attendu sous 30 jours, épreuve exigée pour les services de criticité Élevée, reprise à quatre yeux désactivée. Les revoir avant le premier exercice.
- **Serveur MCP** : un huitième outil de lecture, `reconstruction_capacity`. Un assistant déjà relié le voit à sa prochaine connexion ; rien à reconfigurer.
- **Preuve NIS 2** : « Joindre l'état de la résilience » porte désormais l'indice, les exercices et la préparation. Une preuve déjà jointe garde son contenu ; la joindre de nouveau la remplace.
- **Agent d'inventaire** : son code est identique à celui de la 1.2.0, et un agent 1.2.0 continue de déposer son inventaire. Ses archives portent toutefois le numéro 1.3.0 et sont jointes à la release, avec `SHA256SUMS` et l'attestation de provenance : tant qu'un agent reste en 1.2.0, la console le signale comme antérieur à l'API (CFG-62). Redéployer les archives fait disparaître ce signalement ; rien ne presse.
- **Mode démonstration** : il charge la continuité des services. Une démonstration déjà chargée ne change pas : le chargeur ne fait rien si des données existent.
- **Construire depuis les sources** : mêmes outils que la 1.2.0 (SDK .NET 11, Node.js 26) ; aucune dépendance nouvelle.

## [1.2.0] — 2026-12-18

Cartographie de la CMDB et résilience (F19), agent d'inventaire pour les postes Windows et Linux,
référentiel NIS 2 configurable et preuves calculées, identité et heure de l'organisation (F16),
rédaction assistée (F17), portefeuille des projets, interface revue sur téléphone et passage à
.NET 11. Sept migrations de la base, toutes additives. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.2.0` et `latest` ; archives de
l'agent d'inventaire jointes à la release.

**Réserves** : la rédaction assistée est mesurée sur un jeu fictif et un seul modèle (qwen2.5:7b),
la note de relecture de dix brouillons reste à consigner (RED-12) ; l'agent d'inventaire n'a ni
signature de code ni mise à jour automatique ; l'inventaire WinRM reste à valider sur un Windows
réel (CFG-57) ; RAG-10 et TRI-12 sont mesurés sur des données fictives ; la gestion de la
continuité des services (F20) est spécifiée mais pas implémentée ; pas de démonstration en ligne ;
l'interface n'existe qu'en français.

### Ajouté

- **Cartographie de la CMDB** (F19, étape 2 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : Configuration › Cartographie dessine la CMDB en trois tiers (Tier 2 Métier, Tier 1 Applications et données, Tier 0 Infrastructure et composants techniques), avec des filtres (périmètre, environnement, tier, type, criticité, service), la recherche d'un élément, le zoom, une vue d'ensemble et des flèches qui suivent la propagation d'une panne (CAR-07, CAR-10). Chaque carte a sa vue en tableau, exportable en CSV (CAR-11). La fiche d'un service gagne un onglet « Cartographie » (CAR-05) ; celle d'un CI, « Voir sur la carte » (CAR-06). La bibliothèque de dessin (React Flow) n'est chargée qu'à l'affichage d'une carte.
- **Reconstruction** : la fiche d'un CI gagne un onglet « Reconstruction » : durée, site de secours, procédure désignée par la référence d'un article de connaissance, automatisation, niveau de confiance. La fiche dit ce qui manque pour être complète. Le propriétaire ou un gestionnaire y enregistre les tests de restauration (CAR-15, CAR-17).

- **Cartographie de la CMDB, côté API** (F19, étape 1 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : cartes d'un service (`GET /api/services/{id}/map`), d'un CI (`GET /api/configuration-items/{id}/map?depth=`) et de la CMDB filtrée (`GET /api/configuration-items/map`), en trois tiers : Tier 2 Métier (les services), Tier 1 Applications et données, Tier 0 Infrastructure et composants techniques (CAR-01, CAR-05 à CAR-07). Un CI d'un autre périmètre y figure sans être décrit, et la carte se poursuit au-delà (CAR-08). Le dessin suit avec l'étape 2.
- **Données** : un type de CI « Données » (jeu de données : RTO, RPO, RGPD) et les relations *Possède*, *Lit* et *Écrit*, d'une application vers des données ; la perte des données touche les applications qui s'en servent, et des données ont au plus une application propriétaire (CAR-02, CAR-03).
- **Continuité d'un service** : RTO et RPO cibles, saisis sur la fiche du service (CAR-04).
- **Reconstruction, côté API** : fiche de reconstruction d'un CI (durée, site de secours, procédure tirée d'un article de connaissance, automatisation, confiance) et tests de restauration, enregistrés par le propriétaire du CI ou un gestionnaire (CAR-15, CAR-17) ; l'onglet suit avec l'étape 2.

- **Preuve NIS 2 de la résilience** (F19, étape 4 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : sur une exigence de cartographie, de continuité et reprise d'activité ou d'exercices et de tests, « Joindre l'état de la résilience » ajoute une preuve figée à sa date, calculée dans le périmètre de l'évaluation. Elle compte :
  - les services cartographiés, ceux qui ont un RTO et un RPO cibles, ceux dont la reconstruction tient le RTO ;
  - les composants critiques à fiche complète ;
  - les tests de restauration à jour, échoués ou jamais faits ;
  - les écarts de continuité.

  Elle se joint à côté de celle de la découverte, et l'export l'apporte (CAR-19).
- **Indicateurs de la résilience** dans le reporting de la configuration, pour les gestionnaires, avec leur export (CAR-20).
- **Serveur MCP** : un outil `service_map`, en lecture seule. Pour un service, il donne sa carte, ses écarts de continuité et son ordre de reconstruction ; pour un CI, sa carte. « Mon travail » porte aussi les tests de restauration à refaire (CAR-21).

- **Résilience** (F19, étape 3 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) :
  - **Simulation d'une panne** sur la carte : un élément choisi, ce qu'il touche de proche en proche jusqu'aux services, sans rien modifier ni notifier (CAR-12).
  - **Écarts de continuité** d'un service, signalés sur sa carte et dans Configuration › Résilience, sans blocage (CAR-13) :
    - une application ou des données plus lentes à rétablir que son RTO cible, ou sans RTO ;
    - des données au RPO plus long que son RPO cible ;
    - une durée estimée de reconstruction au-delà du RTO cible.
  - **Composants critiques** : les CI dont la perte touche un service de criticité Élevée ou une application Vitale, classés par services touchés, avec l'état de leur fiche de reconstruction (CAR-14).
  - **Onglet « Reconstruction » d'un service** : l'ordre de reconstruction en vagues et la durée estimée par le chemin critique, comparée au RTO cible (CAR-16, CAR-18).
    - Un CI sans durée rend l'estimation incomplète et est nommé.
    - Un cycle de dépendances est signalé, sans ordre.
    - Export CSV et impression, à joindre au plan de reprise.
  - **Tests de restauration à refaire** : CI dont un service dépend, sans test réussi depuis 12 mois. Ils apparaissent dans la console (Mon travail pour le propriétaire, Relances pour les gestionnaires) et dans Configuration › Résilience (CAR-17).

- **Agent d'inventaire, côté S-Aloha** : dans Découverte du réseau, un onglet « Agents
  d'inventaire » crée les jetons d'enrôlement d'un périmètre (affichés une seule fois), suit et
  révoque les agents, et règle leur fréquence d'envoi (24 heures par défaut). Un agent enrôlé
  dépose l'inventaire de son poste au sas de staging, source « Agent », rapproché comme les
  autres actifs ; un agent silencieux depuis 30 jours ou en retard de version est signalé dans
  les relances de la console (CFG-58 à CFG-62). L'exécutable de l'agent suit.

- **Agent d'inventaire** : un service léger pour les postes Windows x64 et Linux x64 que la
  découverte sans agent n'interroge pas. Enrôlé par un jeton de périmètre (effacé ensuite), il
  envoie l'inventaire du poste (système, constructeur, modèle, numéro de série, interfaces,
  logiciels, services) au sas de staging, au démarrage puis à l'intervalle du périmètre, en
  HTTPS seulement, sur le réseau de l'organisation ; aucune donnée d'utilisateur.
  `saloha-agent inventory` montre ce qui serait envoyé. Scripts d'installation fournis
  (service Windows sous `LocalService`, unité systemd durcie) ; documentation complète dans
  la référence, page « Agent d'inventaire » (CFG-63).

- **Agent d'inventaire publié avec chaque version** : la release porte ses archives Windows x64
  (`saloha-agent.exe`, `install.ps1`) et Linux x64 (binaire, `install.sh`, unité systemd),
  `SHA256SUMS` et une attestation de provenance de la CI, vérifiable par
  `gh attestation verify` ; ni signature de code ni mise à jour automatique (CFG-64).

- **Projets** : trois vues prédéfinies du registre dans le menu de l'espace Projets, comme pour les incidents : « Mes projets » (ceux que je pilote), « En cadrage » et « En cours ».

- **Preuve NIS 2 de la découverte** : sur une exigence de recensement, de cartographie ou de
  maintien en condition, « Joindre l'état de la découverte » ajoute à la réponse l'état du
  périmètre de l'évaluation, figé à sa date : CI par type, sas de staging, actifs inconnus,
  fins de support dépassées ou proches, dernier scan réussi, agents d'inventaire actifs et
  silencieux. Une seule par réponse : la joindre de nouveau la remplace ; l'export la cite par
  son titre daté (NIS-25).

- **Référentiel NIS 2 configurable** : l'Admin importe une structure complète en CSV ou XLSX
  (Paramétrage › Référentiel NIS 2 : vérifier, puis enregistrer ; une ligne fautive refuse le
  fichier), qui remplace le ReCyF embarqué comme version en vigueur ; il l'exporte pour la
  modifier et peut revenir à la structure embarquée (NIS-26). Les évaluations validées gardent
  les exigences qu'elles ont évaluées.
- **Niveaux et maturité par niveaux** : chaque exigence peut porter un niveau de 2 à 5, réglé
  par l'Admin ; quand toutes les exigences évaluées en ont un, la maturité est le plus haut
  niveau entièrement noté 3, sinon les seuils de score restent la règle (NIS-27, NIS-28). La
  synthèse, l'export et le reporting disent la règle appliquée.

- **Identité de l'organisation** : dans Administration › Organisation, l'Admin règle le nom et le nom court de l'organisation, un message pour la page de connexion, le contact du support (courriel, téléphone, lien) et un logo pour fond clair et pour fond sombre, avec un aperçu du panneau et de la page de connexion dans les deux thèmes ; chaque modification est tracée au journal d'audit (ORG-01, ORG-03, ORG-05, ORG-06).
- **Co-marquage** : le logo et le nom de l'organisation passent en tête du panneau de navigation, de la page de connexion et du titre de l'onglet ; S-Aloha reste nommé, et le lien « Code source · AGPLv3 » reste sur la page de connexion et dans la navigation. Sans réglage, rien ne change à l'écran (ORG-02, ORG-04).
- **Support** : le contact du support paraît sur la page de connexion, sur les pages d'erreur et au pied des courriels (ORG-06).
- **Lecture publique** : `GET /api/organisation` rend, sans connexion, le nom, le nom court, le message, le contact du support, la présence et la version des logos, et le fuseau ; `GET /api/organisation/logo` sert les logos (ORG-05, ORG-07).

- **Organisation** : l'Admin règle le fuseau de l'organisation, le calendrier ouvré proposé aux nouveaux services et l'heure du résumé quotidien (`GET/PUT /api/admin/settings/organisation`, ORG-10, ORG-16, ORG-18) ; la page Santé dit si le fuseau est trouvé. À la mise à niveau, le fuseau prend la valeur de `Discovery:TimeZone`, sinon `Europe/Paris`.

- **Administration › Organisation** : une page pour l'Admin, carte « Heure » — fuseau de l'organisation choisi dans une liste avec recherche, heure de l'organisation, calendrier ouvré proposé aux nouveaux services, heure du résumé quotidien (ORG-10, ORG-16, ORG-18).
- **Nouveau service** : son formulaire est prérempli du calendrier ouvré de l'organisation (jours, plage horaire, jours fériés), sans effet sur les services existants (ORG-16).

- **Projets** : page « Portefeuille » dans l'espace Projets — projets en cours ou suspendus, avancement moyen, projets hors tolérance, risques ouverts et critiques, tableau d'avancement (hors tolérance d'abord), projets par méthode et matrice des risques (PRJ-35). L'espace Projets a deux sous-entrées : « Registre » et « Portefeuille ».

- **Rédaction assistée, côté API** (F17, étape 1 ; [ADR-0030](docs/decisions/adr-0030-redaction-assistee.md)) : une demande de brouillon se fait à la demande, pour un article tiré d'un incident résolu ou clos, ou pour la revue d'un incident majeur sur le problème relié (`POST /api/assisted-drafting/requests`). Une seule demande ouverte par tâche et par fiche, 20 par utilisateur et par heure, en échec sans nouvelles du conteneur sous 10 minutes (RED-04). La demande garde les droits de son demandeur : les sources se lisent avec eux, notes de travail comprises s'il y a droit (RED-03). Le brouillon n'est visible et décidé que par son demandeur, et n'est jamais recalculé : la fiche qui a changé est seulement signalée (RED-09). Un brouillon d'article accepté devient un article au statut Brouillon, relié à l'incident, dont l'auteur est celui qui accepte (quatre yeux de KB-16 inchangés) ; une revue remplit la description du problème, ou s'y ajoute sous l'intertitre « Revue de l'incident majeur ». Le journal d'audit porte l'origine « Rédaction assistée » (RED-10). Réglages de l'Admin : tâches proposées, bornes des sources, demandes par heure, délai (RED-13). Le conteneur et l'interface suivent : d'ici là, la fonctionnalité reste indisponible.

- **Rédaction assistée, côté conteneur** (F17, étape 2) : le conteneur `features` déclare la rédaction assistée et traite les demandes de brouillon. Il lit les sources avec les droits du demandeur (pour une revue, seuls les incidents majeurs et les enfants qu'il voit), les pseudonymise — personnes nommées par la fiche et auteurs des commentaires compris —, appelle le modèle de langage en priorité sur les analyses de fond, puis dépose le brouillon entier (RED-01, RED-03 à RED-05). La sortie est validée par son schéma, et la revue doit avoir ses quatre parties dans l'ordre. Toute référence, date, heure et nombre du brouillon doit figurer dans les sources, sinon le brouillon est écarté et compté à part (RED-06, RED-07). Un brouillon d'article ne rétablit ni compte ni courriel, et signale les noms d'hôte, adresses et notes de travail sur lesquels il s'appuie (RED-08). Un modèle en panne ou deux brouillons écartés mettent la demande en échec, avec son motif. L'interface suit (étape 3) : d'ici là, rien ne paraît à l'écran.

- **Rédaction assistée, côté interface** (F17, étape 3). Sur un incident résolu ou clos dont la résolution est renseignée, un encadré « Connaissance » liste les articles reliés, ou invite à préparer un brouillon d'article (RED-02) ; sur un problème relié à un incident majeur, son gestionnaire peut préparer la revue de l'incident majeur. La demande suit son cours (« En préparation… ») ; on peut quitter la page, le brouillon attend sur la fiche ; en échec, le motif et « Réessayer ». Seul le demandeur relit le brouillon, côte à côte avec ses sources, le modifie (aperçu Markdown), puis crée le brouillon d'article, remplit la description du problème, le refait ou l'écarte, avertissements de RED-08 et fiche changée affichés au-dessus (RED-09). Administration › Fonctionnalités optionnelles › Rédaction assistée : les réglages (RED-13). Reste la mesure et le calibrage (étape 4) avant de l'activer.

- **Rédaction assistée, mesure** (F17, étape 4 ; RED-11). Dans Administration › Fonctionnalités optionnelles › Rédaction assistée, la mesure par tâche sur 30 et 90 jours :
  - brouillons acceptés tels quels, corrigés (avec la part moyenne du texte retouchée), rejetés, expirés ;
  - brouillons écartés par la validation (forme, faits absents des sources) ;
  - demandes terminées et en échec, et leur durée ;
  - pour les articles, la part publiée dans les 30 jours.

  Une tâche surtout rejetée est signalée. Les gestionnaires lisent les décisions dans le reporting, onglet Fonctionnalités assistées, pour leurs périmètres (REP-70). Pendant la préparation, l'écran donne la durée habituelle d'une demande.
- **Jeu d'essai de la rédaction assistée** (RED-12) : `demo/donnees/redaction-assistee.json`, 30 incidents résolus et 6 incidents majeurs fictifs, avec les faits que chaque brouillon doit reprendre. La mesure sur un vrai modèle se lance par `RED_CALIBRATION_URL` (`tests/SAloha.Features.Tests/DraftingCalibrationTests.cs`).

- **Registres** : chaque registre dit son ordre (« Les plus récents d'abord ») et se trie par ses en-têtes — Référence et Statut partout, Priorité pour les incidents et les problèmes, Échéance pour les demandes et les améliorations ; le tri se lit dans l'adresse. L'API accepte le paramètre `sort` sur la liste d'une pratique (`sort=priority`, `sort=-dueDate`).

### Modifié

- **Configuration › Résilience** : la liste des services lit la CMDB une seule fois pour tous les services, au lieu d'une fois par service ; son temps de réponse ne croît plus avec leur nombre (CAR-13, CAR-18, #565).

- **Administration et réglages** : la page Organisation n'a plus qu'un « Enregistrer » pour l'identité et l'heure (les logos restent appliqués dès le dépôt, et la page le dit) ; un fichier se choisit partout par un bouton (référentiel NIS 2, import de CI, logos) ; le champ d'affectation d'un périmètre a un nom ; un périmètre supprimé se lit en gris sans effacer son bouton « Restaurer ».

- **Fiches** : le bouton plein est le premier pas qui avance (« Résoudre » sur un incident en cours, « Clore » sur un incident résolu, « Confirmer la clôture » sur une demande satisfaite, « Valider » sur une évaluation en cours), placé en tête ; les pas qui arrêtent ou reculent (« Retirer », « Suspendre », « Archiver », « Marquer expiré », « Rouvrir », « Repasser en brouillon »…) restent en contour, et une fiche sans pas qui avance n'a plus de bouton plein.

- **Cartographie** : une relation qui saute une ligne de la carte passe en équerre à droite de la colonne, au lieu de traverser les éléments placés entre ses deux extrémités ; toutes les étiquettes restent lisibles (CAR-10).

- **Service dégradé** : un service est signalé dégradé dès qu'un CI dont il dépend, même indirectement, est hors service, et non plus seulement un CI qui lui est relié ; la fiche du service donne le chemin (CFG-18, CAR-09).

- **Sur téléphone** : les onze registres, les actions correctives et les propositions de la CMDB assistée montrent une carte par ligne au lieu d'un tableau à faire glisser de côté ; chaque valeur porte le nom de sa colonne, et « Appliquer » et « Rejeter » restent dans la carte.

- **Cartographie** : sur téléphone, les filtres se replient sous un bouton « Filtres », qui dit combien sont réglés (« Filtres (2) ») ; la carte ou le tableau s'affiche sans qu'il faille faire défiler six listes. Sur grand écran, rien ne change.

- **Cartographie** : la carte s'ouvre à une échelle lisible, quitte à ne montrer qu'une partie d'une grande CMDB (« Tout voir » donne la vue d'ensemble, « Vue lisible » y revient) ; sur téléphone, la vue en tableau s'ouvre d'abord ; chaque élément de la carte porte l'icône de son type (serveur, réseau, stockage, base de données…).

- **Configuration** : inventaire sans tuile enfoncée à l'ouverture, « Non renseigné » en texte gris plutôt qu'en badge ; fiche de reconstruction lue comme les autres fiches, test de restauration saisi sous des libellés visibles ; convention de nommage aux zones qui grandissent avec le texte et au bouton « Enregistrer » collé en bas de l'écran ; découverte du réseau : un seul bouton de création quand aucune tâche n'existe.

- **Registres** : pendant la création d'un enregistrement, le formulaire prend la place de la liste et de ses filtres au lieu de s'ouvrir au-dessus ; « ← Retour au registre » rend la liste.

- **Mode démonstration** : les données d'exemple comprennent la résilience (cibles de continuité, fiches de reconstruction, tests de restauration), une auto-évaluation NIS 2 renseignée, un incident de sécurité et sa déclaration à l'ANSSI, et deux projets.

- **Interface (interne)** : les alias historiques de couleur sont retirés au profit des jetons, les tailles de texte en ligne passent par l'échelle typographique, les identifiants de six formulaires et boîtes de dialogue sont uniques (`useId`) ; le texte d'aide des préférences de courriel remonte à la taille des aides (il descendait à 10,8 px). Aucun autre changement visible.

- **Interface (interne)** : les pages d'administration (utilisateurs, organisation, doublons, index de recherche, périmètres, fonctionnalités optionnelles et leurs réglages, santé, journal d'audit) et les préférences d'un compte (courriels, jetons d'accès) n'ont plus de style en ligne (27 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 85 au total.

- **Interface (interne)** : le détail d'un service, le sas, l'import de CI, la résilience, l'inventaire, la reconstruction, les analyses de cause racine, les actions correctives, les registres des problèmes et des changements, le calendrier des changements, le suivi d'une amélioration et les versions envoyées d'une déclaration n'ont plus de style en ligne (35 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 50 au total.

- **Interface (interne)** : les derniers styles en ligne à valeur fixe disparaissent (35, dans les composants communs des fiches et des registres, l'emblème, le reporting, le tableau et le burndown d'un projet agile), remplacés par des classes au rendu identique, vérifié par captures ; il n'en reste que 15, tous calculés (largeur d'une barre, retrait selon la profondeur…), et le test de cohérence refuse désormais un style en ligne fait de seuls littéraux.

- **Interface (interne)** : la fiche d'un problème et la découverte du réseau n'ont plus de style en ligne (45 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne de l'interface passe de 400 à 335, et de 25 à 21 par fichier.

- **Interface (interne)** : la fiche d'un CI et le référentiel NIS 2 n'ont plus de style en ligne, hors le retrait calculé de la vue d'impact (40 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 295 au total et 17 par fichier.

- **Interface (interne)** : le questionnaire d'une évaluation et la fiche d'un article n'ont plus de style en ligne (30 remplacés par des classes, au rendu identique, vérifié par captures) ; le message commun (`Notice`) accepte une classe ; le plafond des styles en ligne passe à 265 au total et 15 par fichier.

- **Interface (interne)** : les fiches d'un accord, d'un périmètre et d'un incident, et la synthèse d'une évaluation, n'ont plus de style en ligne, hors la longueur calculée d'une barre (37 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 230 au total.

- **Interface (interne)** : la fiche d'une demande, le catalogue de demandes, la vue d'ensemble d'un projet et les réglages de la plateforme n'ont plus de style en ligne (33 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 195 au total.

- **Interface (interne)** : la CMDB assistée, le panneau de la carte, les réglages du modèle de langage et « Chercher d'abord » n'ont plus de style en ligne (25 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 170 au total.

- **Interface (interne)** : la fiche d'un actif du sas et celle d'un changement n'ont plus de style en ligne, hors le retrait calculé de la vue d'impact (26 remplacés par des classes, au rendu identique, vérifié par captures sur des données d'essai) ; le plafond des styles en ligne passe à 145 au total et 5 par fichier.

- **Interface (interne)** : les tableaux d'un projet, les suggestions du tri assisté, la comparaison d'évaluations, les modèles de changement standard, les liens et les commentaires d'une fiche n'ont plus de style en ligne (30 remplacés par des classes, au rendu identique, vérifié par captures) ; le plafond des styles en ligne passe à 115 au total et 4 par fichier.

- **Passage à .NET 11** : API, conteneurs `features` et `mcp`, agent d'inventaire et tests en
  `net11.0` ; EF Core, JwtBearer et les bibliothèques Microsoft en 11.0.1, Npgsql EF 11.0.0,
  Swashbuckle 11.0, MailKit 5.1 ; images `sdk:11.0` et `aspnet:11.0`. .NET 11 est maintenu
  jusqu'en novembre 2028, comme .NET 10.
- **Frontend** : construction sur Node.js 26 (LTS) ; React Flow 13.1, Vite 8.4.2, jsdom 31.

- **États vides** : une liste vide dit ce qui manque et mène quelque part — un registre vide propose de créer le premier enregistrement (si le rôle le permet), un filtre sans résultat propose de l'effacer, le catalogue de demandes vide mène le gestionnaire à sa gestion, les modèles de changement standard et les actions correctives d'un problème proposent le premier élément ; un seul bouton de création à l'écran.

- **Évaluations** : la comparaison de deux évaluations ne montre d'abord que les scores qui ont évolué (« Écarts seulement », avec « Tout afficher »), et un objectif déplie ses thématiques ; dans la synthèse, « Par pilier » passe au-dessus de « Par objectif de sécurité », sur toute la largeur.

- **Fiches** : l'en-tête occupe toute la largeur (il passait à la ligne à mi-écran et laissait un « · » seul) ; une échéance dépassée — prise en charge ou résolution d'un incident, demande en retard — sort du gris en badge rouge ; l'onglet ouvert s'écrit dans l'adresse (`?tab=historique`), si bien qu'un lien y mène et que le retour d'une fiche liée le retrouve.

- **Filtres** : les barres de filtres des utilisateurs, du journal d'audit, de l'inventaire, de la cartographie et de l'historique d'une fiche montrent le libellé de chaque champ (« Pratique », « Environnement », « Criticité »…), qui disparaissait dès qu'un filtre était réglé.

- **Listes** : une seule pagination (« 1–25 sur 122 », Précédent, Suivant) pour les registres, le sas de staging et le journal d'audit ; aux Connaissances, la recherche par le sens (« Décrivez le symptôme », bouton « Chercher ») ne porte plus le même nom que le filtre de la liste (« Filtrer les articles ») ; sur téléphone, la barre de filtres d'un registre s'aligne (recherche et bouton sur une ligne, un filtre par ligne).

- **Courriels** : leur objet commence par le nom court de l'organisation (« Papeete : 3 nouvelle(s) notification(s) »), « S-Aloha » sans réglage ; leurs heures sont données dans le fuseau de l'organisation, et non plus en UTC (ORG-03, ORG-13).
- **`PUT /api/admin/settings/organisation`** : un champ absent reste inchangé, une valeur vide efface un champ facultatif ; la carte « Identité » et la carte « Heure » s'enregistrent chacune à part.

- **Heure de l'organisation** : « aujourd'hui », les retards, les périodes du reporting et du journal d'audit, l'année des références et la date de revue par défaut se calculent dans le fuseau de l'organisation, et non plus en UTC (ORG-12).
- **SLA** : un service sans fuseau compte ses heures dans celui de l'organisation, et non plus en UTC ; les échéances déjà calculées des incidents existants ne changent pas (ORG-15).
- **Découverte** : les fenêtres de scan suivent le fuseau de l'organisation ; `Discovery:TimeZone` n'en est plus que la valeur initiale (ORG-17).
- **Courriels** : le résumé quotidien part chaque jour à l'heure réglée (07:30 par défaut), heure de l'organisation, au lieu de 24 heures après le précédent (ORG-18).

- **Heures affichées** : toutes les heures s'affichent dans le fuseau de l'organisation, pour tous les utilisateurs ; quand le poste est dans un autre fuseau, le décalage suit l'heure (« 09:12 UTC+1 ») (ORG-13).
- **Champs « date et heure »** : formulaires, périodes de gel, prise de connaissance d'un incident et envoi d'une déclaration se saisissent à l'heure de l'organisation, quel que soit le poste, et le disent sous le champ (ORG-14).
- **Exports CSV** : les heures du reporting et du journal d'audit sont données dans le fuseau de l'organisation, nommé dans l'en-tête de leur colonne (« Date (Europe/Paris) ») ; l'en-tête de l'export du journal change en conséquence (ORG-13).
- **Jours de l'organisation** : les relances par notification (retards, revues, échéances), la semaine en cours du tableau de bord, les SLA à revoir et la preuve NIS 2 de la découverte comptent les jours dans le fuseau de l'organisation, et non plus en UTC ; côté interface, « aujourd'hui », les périodes du reporting, le journal d'audit et le calendrier des changements aussi (ORG-12).

- **Registres sur un écran de 1 024 px** : les colonnes secondaires (service, assigné, catégorie, propriétaire, méthode…) se lisent sous le titre de la ligne, en gris, au lieu de pousser le statut hors de l'écran ; elles reviennent en colonnes dès que la place suffit.

- **Sur téléphone** : la carte par ligne s'étend au calendrier des changements, aux écarts d'une évaluation, aux composants d'un projet (phases, jalons, livrables, risques), au respect mensuel d'un accord, au plan de reconstruction d'un service, aux déclarations d'un incident et aux mesures des fonctionnalités assistées. Dans une carte, le titre vient toujours sous la référence et le statut.

- **Sur téléphone** : la carte par ligne s'étend à la carte de la CMDB en tableau, au catalogue de demandes, aux tâches d'une demande, aux accords d'un service, aux tests de restauration d'un CI et aux affectations d'un périmètre.

- **Console** : dans le tableau des relances, le motif se lit comme une cellule et non plus comme un en-tête gris en capitales ; sur téléphone, chaque relance est une carte, les références les plus anciennes entières.
- **Registres** : le registre commun passe par le tableau commun, sans changement visible.

- **Sur téléphone** : la carte par ligne s'étend au sas de staging, aux analyses de la CMDB assistée, à la découverte du réseau (tâches, identifiants, fins de support, clés et certificats, jetons et agents), aux réglages NIS 2 et aux appels du modèle de langage. Les boutons de retrait d'une relation de CI reçoivent un nom lu par les lecteurs d'écran.

- **Sur téléphone** : la carte par ligne s'étend au reporting, aux onglets Liens et Historique des fiches, à l'inventaire, à la résilience, aux modèles de changement standard, au journal d'audit, aux périmètres, aux utilisateurs, à la santé de la plateforme et aux jetons d'accès. Ces tableaux passent par un composant commun : en-têtes de colonne lus par les lecteurs d'écran, valeur vide écrite « — » partout.

- **Interface** : toutes les tailles de texte passent par l'échelle typographique. Les cellules, champs, boutons, onglets et liens du menu passent de 14 à 15 px, la taille que l'échelle réserve au corps de texte et aux champs : plus lisibles, au prix de quelques titres sur deux lignes dans les tableaux. Les petits textes (badges, surtitres, graduations) passent à 11,5 px, les grands chiffres à 32 px ; le titre de page sur téléphone passe à 28 px.

- **Interface (interne)** : dans la feuille de style, les 27 tailles de texte écrites en pixels qui valaient déjà un jeton de l'échelle typographique passent par ce jeton (rendu identique) ; le test de cohérence l'exige désormais et empêche les tailles hors de l'échelle de se multiplier.

- **Interface** : le sous-titre des registres dit ce qu'on y fait (« Déclarez une panne, suivez sa résolution et son SLA. ») ; les pages « Registre des CI » et « Accords (SLA) » portent le nom de leur entrée de menu ; une fonctionnalité optionnelle est « Désactivée » (et non plus « Coupée »), son détail d'exploitation replié sous « Détail technique » ; la console mène au groupe « À suivre » par un lien sous les tuiles ; les émojis (personne, groupe, sablier, flocon) sont remplacés par des icônes au trait.

- **Images publiées** : `latest` suit la plus haute version publiée ; une version corrective d'une série plus ancienne publie son tag sans faire reculer `latest`. Seul un tag `vX.Y.Z` (trois nombres, sans suffixe) poussé par le mainteneur publie des images.

### Corrigé

- **Tri assisté** : un incident changé de périmètre quitte la panne probable de son ancien périmètre, qui se ferme s'il lui reste moins de deux incidents ouverts ; la console ne compte que les incidents restés dans le périmètre de la panne (PER-07, TRI-11).

- **CMDB assistée** : les propositions d'un CI changé de périmètre le suivent ; elles passent dans la file du gestionnaire du nouveau périmètre (PER-07).

- Le titre de la page du registre et le lien de retour de la fiche d'évaluation disent désormais
  « Évaluations », comme le menu, au lieu de « Conformité NIS 2 » (#478).

- **Niveaux de service** : un mois sous la cible le dit en toutes lettres (« sous la
  cible »), pour le respect comme pour la disponibilité, au lieu d'un seul « ⚠ »
  (#501).

- **Reporting des demandes** : une demande satisfaite le jour de son échéance saisie compte dans les délais (REQ-41).
- **Relances** : la date d'un instant (mise en œuvre d'un changement, dernière activité, dernière vérification, échéance calculée) est celle de l'organisation ; une relance déjà envoyée peut l'être une seconde fois après la mise à niveau si sa date affichée change.

- **Incidents** : le rattachement d'un incident à un parent, et son détachement, sont tracés dans son historique, avec les références de l'ancien et du nouveau parent (INC-16, SOC-20, #539).
- **Fonctionnalités assistées** : une valeur connue envoyée au modèle sous un jeton (compte, nom d'hôte, adresse) n'est plus remplacée à l'intérieur d'un mot ni d'une adresse plus longue (« administrateur », `10.1.2.34`), et un courriel est remplacé en entier (OPT-24, #541).

- **Serveur MCP** : dans le plan de reconstruction de `service_map`, les noms des CI sans durée et ceux d'un cycle sont marqués comme saisis par un utilisateur (`userEntered`), comme les titres des vagues (MCP-07, CAR-21, #563).

- **Plan de reconstruction** : un cycle de dépendances ne nomme plus que les CI qui en font partie, et non tout ce qui en dépend (onglet « Reconstruction » du service, export CSV, outil MCP `service_map` ; CAR-16, #564).

- **Accessibilité** : le focus du clavier ne sort plus des boîtes de dialogue, de la palette « Aller à » ni du tiroir de navigation ; l'onglet du navigateur porte le titre de la page ouverte (« INC-2026-0038 — … · S-Aloha ») ; le menu « ⋯ Plus » d'une fiche se ferme par Échap ou par un clic ailleurs ; les boutons de la barre mobile font 44 px ; animations et transitions sont coupées quand le système demande un mouvement réduit.

- **Boîtes de dialogue** : quand deux boîtes sont ouvertes l'une sur l'autre (la palette « Aller à » pendant une boîte d'étape), le clavier reste dans celle du dessus et Échap ne ferme qu'elle ; les deux se fermaient ensemble.

- **Console** : le choix d'une tuile s'inscrit dans l'adresse (`/#decisions`) ; au retour d'une fiche, la console rouvre sur ce groupe.
- **Console** : la tuile Décisions compte les actifs du sas à traiter, comme le compteur du menu, et non les vues du sas.
- **Toutes les pages** : les textes réservés aux lecteurs d'écran ne font plus défiler toute la page, barre latérale comprise.
- **Thème clair** : le compteur des listes de la console atteint le contraste minimal (4,5:1).

- **Console** : une tuile à zéro n'est plus un lien inerte annoncé « désactivé », et son chiffre est lisible ; la légende d'Urgent de l'Utilisateur dit ce qu'il y trouve (ses retards et ses SLA en risque).

- **Écran étroit (téléphone)** : la console ne défile plus de côté ; le menu « Plus » d'une fiche reste dans l'écran ; l'en-tête de l'import CSV des CI se coupe au lieu de pousser la page.

- **États vides** : un registre dont la configuration ne donne pas de texte d'état vide affiche « Aucun enregistrement » au lieu de faire échouer la page (aucun registre livré n'était dans ce cas).

- **Plan de reconstruction** : dans l'export CSV, la référence et le titre du service, puis les CI d'un cycle, occupent chacun leur cellule, même quand un titre contient un point-virgule.

- **Fiches** : le bandeau « Panne probable » d'un incident porte une couleur d'alerte (rouge, ambre une fois l'incident parent déclaré majeur) et ses statuts sont des badges ; les suppressions et les retraits (« Supprimer l'analyse », « Supprimer » d'une action, « × » d'un lien, d'une relation, d'une affectation, d'un commentaire) sont en rouge ; les listes à puces ne sortent plus de leur cadre.

- **Fiches** : une action corrective en retard est signalée dans la fiche du problème (échéance en rouge, badge « en retard »), comme dans la liste des actions ; les champs « Référence de l'incident parent », « Requalifier en » et « Motif de la requalification » ont un libellé visible, et leur exemple commence par « Ex. : ».

- **Registres** : le formulaire de création ouvert par « + Nouveau » ou par le menu (« Déclarer un incident ») ne reste plus ouvert au-dessus de la liste quand on revient au registre, et « Fermer » le ferme pour de bon (il revenait au rechargement et au retour d'une fiche).

- **Interface** : une page réservée ouverte par son adresse dit « Accès réservé » au lieu de « Une erreur est survenue (403) » ; la page d'une fonctionnalité optionnelle coupée dit qu'elle n'est pas activée, et à l'Admin où l'activer.

- **Fiches et réglages** : une barre d'onglets plus large que l'écran passe à la ligne au lieu de défiler (huit fiches et la découverte du réseau à 1 024 px, toutes les fiches sur téléphone) ; le nom lu d'un onglet sépare le libellé de son compte (« Liens 6 ») ; sur téléphone, une mention longue de l'en-tête d'une fiche passe à la ligne au lieu d'élargir la page.

- **Journal d'audit** : le filtre « Référence » ignore la casse ; il trouve désormais les réglages (« Organisation », « Messagerie »).

- **Retards** : à l'ouest de Greenwich, une action n'est plus en retard dès l'après-midi de son échéance (à Papeete, dès 14 h) ; l'échéance d'une demande se compare à minuit de l'organisation.

- **Dates du calendrier** : à l'ouest de Greenwich, une échéance, une date de revue ou une fin de support ne s'affiche plus la veille ; une date du calendrier n'est jamais convertie (ORG-11).
- **Demandes** : une échéance saisie au jour n'est plus en retard dès ce jour-là à l'ouest de Greenwich ; elle court jusqu'à minuit, heure de l'organisation (REQ-30, ORG-11).

- **Recherche, pièces jointes** : le plafond de lecture du XML d'un document Office (20 millions de caractères, RAG-12) vaut pour le fichier entier, toutes ses parties confondues ; au-delà, le texte déjà extrait est gardé.

- **Reporting** : la barre d'onglets ne défile plus horizontalement (libellés courts, passage à la ligne sur un écran étroit), les filtres et les exports sont sur la ligne du titre, une valeur nulle n'a plus de barre, et les cartes de graphiques ne dépassent plus de l'écran d'un téléphone. Ailleurs, une barre d'onglets trop large estompe le bord où il reste des onglets et garde l'onglet choisi visible.

- **Sas de staging** : « Actif suivant → », cliqué une seconde fois pendant le chargement de l'actif suivant, ramenait à cet actif au lieu de passer au suivant ou de revenir au sas.

- **Tests** : le test « C3 » de la console attend le défilement vers le groupe de l'adresse au lieu de le lire aussitôt ; il échouait par intermittence (#607).

- **Valeurs** : les nombres d'une fiche et des mesures s'écrivent à la française (« 250 000 », « 99,8 », « 29,0 s ») ; une case décochée répète sa question (« Incident majeur : non ») au lieu d'un « Non » isolé.
- **Registres** : une recherche ou un filtre sans résultat dit « Rien ne correspond à ces filtres » et propose de les effacer, au lieu d'affirmer que le registre est vide.
- **Statuts et chargements** : les statuts encore en texte nu (liens d'une fiche, déclarations d'un incident, modèles de changement, périmètres, criticités de la résilience) sont des badges ; quatre pages d'administration chargent par un squelette au lieu d'une phrase.
- **Divers** : une fiche de reconstruction incomplète dit ce qui manque en mots courts ; « Motif d'abandon » ne s'affiche que pour un projet abandonné ; l'origine d'un résultat de recherche se lit « mêmes mots », « même sujet ».

- **Administration** : les rôles se lisent « Administrateur », « Gestionnaire », « Utilisateur » sur les pages Utilisateurs et Périmètres, comme sur la console (ils y étaient « Admin », « Manager », « User ») ; le journal d'audit nomme un champ comme la fiche (« Catégorie », « Assigné à ») et écrit les dates lisiblement, au lieu du nom technique et de la date brute.

### Sécurité

- **Configuration** : le propriétaire d'un CI n'est changé que par le propriétaire en place (ou un membre du groupe propriétaire) ou par un gestionnaire ; un utilisateur tiers ne peut plus se désigner pour enregistrer ensuite la vérification ou le test de restauration réservés au propriétaire. Un CI sans propriétaire se voit toujours désigner le sien librement (CFG-11, CFG-15, CAR-17). Avant la 1.2.0, un utilisateur tiers le pouvait (#722, avis [GHSA-7f3m-qw72-jc84](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-7f3m-qw72-jc84)).

- **Connaissances** : le responsable d'un article n'est changé que par le responsable en place (ou un membre du groupe responsable) ou par un gestionnaire ; un utilisateur tiers ne peut plus se désigner pour confirmer ensuite la revue, ou effacer une demande d'archivage en attente, à la place du responsable. Un article sans responsable se voit toujours désigner le sien librement (KB-03, KB-17). Avant la 1.2.0, un utilisateur tiers le pouvait (#730, avis [GHSA-7f3m-qw72-jc84](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-7f3m-qw72-jc84)).

- **Composants critiques** : une application Vitale d'un périmètre que l'utilisateur ne voit pas figure dans « Touche » comme « CI d'un autre périmètre », sans référence ni titre ; elle compte toujours pour la criticité du composant (CAR-14, CAR-08).

- **Logos** : seuls le PNG et le WebP sont acceptés, reconnus sur la signature du fichier, de 512 Ko et de 32 à 2 048 pixels de côté au plus ; le SVG est refusé ; les logos sont servis avec leur type et `nosniff`, sans changement de la CSP (ORG-05).

### Retiré

- **Wiki** : le miroir généré de `docs/` est désactivé ; la documentation se lit dans le dépôt.

### Mise à jour

- **Avant de commencer** : sauvegarder la base. La mise à jour se fait directement depuis la 1.1.0 ou la 1.1.1.
- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou `S_ALOHA_VERSION=v1.2.0` pour figer cette version. Aucun service nouveau dans le compose, aucun réglage nouveau à fournir. Le fichier compose passe le service `embeddings` à `ollama/ollama:0.40.21` : le reprendre si le vôtre est une copie.
- **Sept migrations de la base**, appliquées au démarrage de l'API ou par `--migrate`. Elles n'ajoutent que des tables et des colonnes, et allongent une colonne (`Proposals.After` en `text`) ; aucune donnée n'est transformée ni supprimée :
  - `NisConfigurableReferential` (niveau et retrait des exigences, version en vigueur) : rien ne change pour une installation qui garde la structure embarquée ;
  - `InventoryAgents` (jetons d'enrôlement, agents, fréquence par périmètre) ;
  - `AssessmentEvidenceContent` (contenu d'une preuve calculée, figé à sa date) ;
  - `OrganisationSettings` (fuseau, calendrier ouvré proposé, heure du résumé quotidien) ;
  - `OrganisationIdentity` (nom, message, support, logos) ;
  - `AssistedDraftingRequests` (demandes de brouillon, demandeur et demande d'une proposition) ;
  - `CartographyResilience` (RTO et RPO cibles des services, fiche de reconstruction des CI, table `RestorationTests`).
- **Fuseau de l'organisation** : à la mise à jour, il prend la valeur de `Discovery:TimeZone`, sinon `Europe/Paris`. Le vérifier dans Administration › Organisation : les heures affichées, les retards, les SLA des services sans fuseau, les fenêtres de scan et le résumé quotidien (07:30 par défaut) le suivent désormais, et non plus UTC. Les échéances déjà calculées ne changent pas ; une relance déjà envoyée peut l'être une seconde fois si sa date affichée change.
- **Export CSV du journal d'audit** : l'en-tête de la colonne de date nomme le fuseau (« Date (Europe/Paris) ») ; adapter un traitement qui lit cet en-tête.
- **Agent d'inventaire** : ses archives Windows x64 et Linux x64, `SHA256SUMS` et l'attestation de provenance sont jointes à la release ; c'est sa première publication, rien n'est à redéployer. Il ne se met pas à jour seul : aux versions suivantes, l'organisation redéploie les archives, et la console signale un agent d'une version antérieure à l'API. Les routes `/api/agent/…` ne servent qu'au réseau de l'organisation : un reverse proxy exposé sur Internet ne doit pas les publier.
- **Propriétaire d'un CI, responsable d'un article** : un utilisateur qui n'est ni l'un ni l'autre, ni gestionnaire, ne peut plus les changer (400). Voir « Sécurité ».
- **Construire depuis les sources** : SDK .NET 11 (et `dotnet-ef` en version 11 pour créer une migration), Node.js 26 ; l'interface gagne la dépendance `@xyflow/react` (React Flow, licence MIT), dans un morceau à part.

## [1.1.1] — 2026-12-10

Version corrective de sécurité, tirée de la 1.1.0 : elle n'apporte que la correction de la
CVE-2026-128145. Aucune migration de la base, aucun changement de configuration. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.1.1` et `latest`.

### Sécurité

- **Dépendance de l'API** : `Microsoft.Bcl.Cryptography`, tirée par la validation des jetons, passe de la 10.0.2 à la 10.0.16, qui corrige un déni de service de .NET ([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), gravité haute). Les images, reconstruites, embarquent aussi le runtime .NET 10.0.16, visé par le même avis jusqu'à la 10.0.15.

### Mise à jour

- Depuis la 1.1.0 : `docker compose pull` puis `docker compose up -d` (ou `S_ALOHA_VERSION=v1.1.1`). Aucune autre étape.

## [1.1.0] — 2026-12-05

Correctif de sécurité de la découverte du réseau (CFG-46), navigation en espaces et contenu des
pages revu (chantier F15), qualité des fonctionnalités assistées dans le reporting des
gestionnaires. Aucune migration de la base. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.1.0` et `latest`.

**Réserves** : celles de la 1.0.0 demeurent (RAG-10 et TRI-12 mesurés sur des données fictives,
WinRM à valider sur un Windows réel, F12 et F13 phase 4 spécifiés mais pas implémentés, pas de
démonstration en ligne, `dotnet format` absent de la CI) ; l'interface n'existe qu'en français.

### Ajouté

- **Reporting › Fonctionnalités assistées** : les gestionnaires voient la qualité du tri assisté
  (par champ) et de la CMDB assistée (par tâche) sur la période et leurs périmètres : part des
  suggestions acceptées, corrigées, rejetées, laissées ou expirées, et celles en attente
  (REP-70, TRI-15, CMA-13). L'onglet paraît quand une fonctionnalité assistée est activée.

- **Application mobile** : [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), client
  iOS et Android de l'API (Expo, dépôt à part), est référencée dans le README et la
  documentation : connexion par jeton, adresse à configurer (`EXPO_PUBLIC_API_URL`), sécurité
  du jeton sur le téléphone.

- **Console** : les gestionnaires y voient les pannes probables du tri assisté (« Urgent ») et les
  propositions de la CMDB assistée à décider, par tâche (« Décisions »), quand ces fonctionnalités
  sont activées.

### Modifié

- **Chargements** : les pages, les fiches et leurs onglets montrent un squelette pendant le
  chargement, annoncé aux lecteurs d'écran, au lieu de « Chargement… » en texte brut.

- **Statuts et dates** : les statuts s'affichent partout en badge de couleur (console, actions
  correctives, catalogue de demandes) et les dates au même format dans toutes les pages ; les
  intertitres des cartes ont tous la même allure.

- **Inventaire** : les tuiles de synthèse ouvrent la liste qu'elles comptent (applications à
  compléter, fin de support dépassée, garantie expirée) ; une application à la gouvernance
  incomplète le dit dans sa ligne, pas seulement par sa couleur ; la colonne RTO / RPO ne se
  coupe plus.

- **Modèles de changement standard** : chaque modèle proposé a son bouton « Créer un
  changement », qui ouvre la déclaration en Standard, le modèle choisi ; un modèle suspendu
  après un échec est signalé en tête de page, avec sa revue pour les gestionnaires.

- **Accessibilité des onglets** : sur les fiches, le reporting, les catégories, l'inventaire, la
  découverte du réseau et le sas de staging, les onglets se parcourent aux flèches du clavier
  (Début et Fin compris) et chacun annonce le panneau qu'il montre ; la période des mesures du tri
  assisté et de la CMDB assistée (30 ou 90 jours) est un choix à bascule.

- **Fiches** : la vérification et la découverte d'un CI, le cycle d'un article et ses versions
  publiées passent dans la colonne de contexte, à côté des informations ; l'en-tête d'une fiche
  ne coupe plus une date ou un montant en fin de ligne (projets notamment).
- **Conformité NIS 2** : dans la synthèse, un pilier ou un objectif sans réponse dit « Pas encore
  évalué », sans amorce de barre.

- **Problèmes** : le registre est celui des autres pratiques (filtres et page dans l'adresse,
  lignes en liens, « Dont je suis gestionnaire », 25 lignes par page) ; ses colonnes disent le
  gestionnaire et le nombre d'actions correctives, « dont N en retard ».
- **Actions correctives** : chaque action mène à la fiche de son problème, sur l'onglet des
  actions et à sa place ; une action en retard le dit en toutes lettres ; le filtre de statut a
  son libellé.
- **Fiche d'un problème** : l'onglet des actions correctives donne son nombre par la pastille
  commune des onglets.

- **Convention de nommage** : un seul « Enregistrer les modifications » pour tous les types de
  CI, qui dit lesquels ont changé.
- **Administration** : les introductions de l'index de recherche et de la messagerie parlent
  à l'utilisateur, sans nom de réglage d'exploitation ; Santé et Fonctionnalités optionnelles
  renvoient l'une à l'autre pour l'état des conteneurs.

- **Reporting** : les indicateurs de l'instant (incidents majeurs en cours, changements de la
  semaine) disent qu'ils ne suivent pas la période ; la carte « Incidents et problèmes ouverts
  par priorité » porte son vrai nom ; le rapport imprimé indique le périmètre, comme l'export
  CSV.

- **Fiches** : ce qui presse vient au-dessus du formulaire : panne probable et suggestions du
  tri assisté, déclarations réglementaires (incident), propositions de la CMDB assistée (CI),
  échéances légales (déclaration).

- **Fiches** : les étapes suivantes s'offrent en boutons (« Passer à : Résolu ») qui font paraître
  les champs de l'étape et disent ce qu'il reste à renseigner ; un incident ne montre plus que
  les champs qui servent à son statut (résolution, motif d'attente, de réouverture,
  d'escalade) ; les règles de la pratique sont repliées ; les onglets Liens, Commentaires et
  Pièces jointes affichent leur nombre.

- **Console** : cinq lignes par liste, son total en tête et « Voir les N » pour tout afficher ;
  les relances de l'équipe tiennent en un tableau, une ligne par motif, dépliable ; les
  relances personnelles rejoignent « Mon travail » ; pannes probables et propositions de la
  CMDB assistée marquées « Assisté ».
- **Console vide** : elle propose de déclarer un incident, de faire une demande, de chercher
  une solution, et le serveur MCP s'il est activé.

- **Registres** : 25 lignes par page avec le total ; filtres, recherche et page dans l'adresse
  (une vue se partage et se retrouve au retour d'une fiche) ; la référence et le titre sont des
  liens ; un squelette pendant le chargement.
- **Incidents** : vues « Mes incidents », « Non pris en charge », « SLA en risque » et
  « Majeurs » dans le panneau.
- **Déclarer un incident** : cas similaires et suggestions du tri en face des champs ; le
  formulaire dit ce qui manque ; « C'est la même panne » rattache l'incident créé à l'incident
  ouvert proche plutôt que d'en faire un doublon.

- **CMDB assistée** : la file des propositions d'abord, avec des pastilles par tâche comptées,
  les filtres de périmètre et de CI et « tout sélectionner » ; une décision par lot montre sa
  progression et verrouille les boutons ; le lancement d'une analyse s'ouvre à la demande,
  l'historique est replié ; l'Admin lit la part acceptée sur 30 jours en une ligne.
- **Sas de staging** : liste filtrée et paginée par l'API, lignes en liens, proposition de la
  CMDB assistée dans la ligne ; « Rapprocher les correspondances sûres » et « Ignorer la
  sélection » ; la fiche d'un actif propose « Actif suivant → » et place la décision à côté de
  ses preuves.

- **Jetons d'accès** : la mise en route du serveur MCP tient en trois étapes — créer un jeton,
  configurer l'assistant avec un exemple prérempli, vérifier que le premier appel est arrivé ;
  « Copier » confirme la copie.
- **Messages et confirmations** : une erreur est annoncée aux lecteurs d'écran ; les
  confirmations du navigateur laissent place à une boîte qui nomme l'action.
- **Fonctionnalités optionnelles** : un tableau d'état en tête de page, le modèle de langage
  avant les cartes, les réglages de chaque fonctionnalité repliés.

- **Console et notifications** : une clé d'hôte SSH ou un certificat changé paraît dans
  « Urgent » des gestionnaires du périmètre et leur est notifié, courriel compris.
- **Connexion** : après la connexion, la page demandée s'ouvre (lien d'une notification, fiche
  partagée) ; un échec de connexion est annoncé.
- **Catalogue de demandes** : des cartes « Demander » qui ouvrent la demande, le modèle choisi ;
  la gestion du catalogue est réservée aux gestionnaires.
- **Calendrier des changements** : cinq semaines navigables ; les périodes de gel sont posées sur
  les semaines, et un changement qui y tombe est signalé.
- **Questionnaire NIS 2** : plusieurs objectifs ouverts, « Sans réponse seulement » et « Exigence
  suivante sans réponse ».
- **Textes** : plus d'identifiant de règle interne dans les pages.

- **Fiches** : les étapes sont des boutons nommés (« Prendre en charge », « Résoudre »,
  « Autoriser »…) ; chacun ouvre une boîte qui ne demande que ce que l'étape exige. Les
  informations se lisent par blocs, chacun avec son « Modifier » ; le contexte (tri assisté,
  même panne, cause sous-jacente, cas similaires) tient dans une colonne à droite ; la
  transition forcée, le changement de périmètre et la suppression passent dans « ⋯ Plus ».
- **Déclarations réglementaires** : le temps restant avant l'échéance dans l'en-tête, la frise
  des étapes légales, « Marquer comme envoyée » avec la date proposée et l'aperçu du contenu
  figé ; chaque rubrique manquante mène à son champ.
- **Problèmes** : la fiche rejoint celle des autres pratiques, pièces jointes comprises.
- Un article s'ouvre sur sa lecture, une évaluation sur son questionnaire, un projet sur son
  tableau.

- **ITIL sans numéro d'édition** : documentation, modèle d'issue et image de partage citent les
  pratiques ITIL sans numéro d'édition.

- **Navigation en espaces** (ADR-0027) : un rail d'espaces (Pilotage, Pratiques, Projets,
  Conformité, Assistance, Réglages) et un panneau qui montre l'arbre de l'espace choisi,
  sous-entrées toujours visibles ; la liste ne dépasse plus l'écran, pour aucun rôle.
- **Assistance** : tri assisté, CMDB assistée et serveur MCP ont leur espace dans le rail dès
  qu'ils sont activés, et une pastille « Assisté » sur les entrées qu'ils alimentent.
- **Palette « Aller à »** (Ctrl K) : une page du menu, une fiche récente, une création, ou une
  fiche par sa référence ; **« + Nouveau »** ouvre le formulaire du registre.
- **Compteurs** du sas de staging et des propositions de la CMDB assistée ; **épinglés et
  récents** dans l'espace Pilotage.
- **Libellés** : « Gestion des services IT », « Amélioration continue », « Évaluations »,
  « Conformité » ; les jetons d'accès ont leur page (Réglages › Mon compte).

### Corrigé

- **Menu Configuration** : « Sas de staging » et « CMDB assistée » s'affichent selon le rôle de
  gestionnaire d'un périmètre, comme l'API, et non plus selon le rôle AD (#439).

- **Accessibilité des formulaires** : chaque libellé désigne son champ, dans tous les
  formulaires ; un champ obligatoire et son aide sont annoncés aux lecteurs d'écran.
- **Pièces jointes et import des constructeurs** : un vrai bouton ouvre le choix du fichier,
  atteignable au clavier.
- **Boutons de retrait** : « × » dit ce qu'il retire (lien, commentaire, personne) ; le champ
  de liaison par référence a un libellé.

- **Fiches** : une saisie en cours n'est plus effacée quand une action d'un encadré recharge la
  fiche (appliquer une suggestion, rattacher, enregistrer les attributs d'un CI), ni en changeant
  d'onglet ; quitter une fiche modifiée demande confirmation.

- **Console** : un incident en risque dont on est responsable n'est plus compté deux fois.
- **API de la console** : `GET /api/console?limit=` plafonne chaque liste et rend son total ; sans
  `limit`, la réponse reste entière.

- Le calendrier des changements ne tombe plus quand un changement urgent est planifié.

- Sur une fiche avec colonne de contexte (problème, incident…), les informations ne restent plus
  affichées au-dessus de l'onglet ouvert (analyse de cause racine, actions correctives…).
- En déclarant un incident, les suggestions du tri assisté s'affichent en face des champs, avant
  les cas similaires.

- Fonctionnalités optionnelles : le tableau des états n'est plus encadré deux fois, et les cases
  des réglages du tri assisté et de la CMDB assistée s'alignent avec leur libellé.

### Sécurité

- **Découverte du réseau** : une tâche de scan qui utilise un identifiant du coffre (SNMP, SSH,
  WinRM, Proxmox VE, vCenter, compte de domaine) est créée par l'Admin, seul à en changer le
  type, la cible, le port ou l'identifiant. Un gestionnaire de périmètre pouvait jusqu'ici viser
  un hôte de son choix et y recevoir le secret de l'identifiant ; il garde le lancement, la
  planification, l'activation et les scans sans identifiant (CFG-46).

### Retiré

- L'ancien formulaire d'édition des fiches et la liste « Statut » : toutes les fiches passent par
  les étapes nommées et les blocs en lecture.

### Mise à jour

- **Images** : `docker compose pull` puis `docker compose up -d` (défaut `latest`), ou
  `S_ALOHA_VERSION=v1.1.0` pour figer cette version. Aucune migration de la base, aucun réglage
  nouveau.
- **Tâches de scan avec identifiant** : relire, dans Réglages › Paramétrage › Découverte du
  réseau, la cible de chaque tâche qui utilise un identifiant du coffre et qu'un gestionnaire a
  créée ou modifiée : la mise à jour n'en change aucune. Une cible douteuse se corrige par l'Admin,
  et le secret de l'identifiant se remplace (CFG-45, CFG-46).

## [1.0.0] — 2026-11-24

Première version stable : tri assisté des tickets, CMDB assistée et serveur MCP (optionnels,
activés par l'Admin, hors de l'API), dix pratiques ITIL reliées, conformité NIS 2,
découverte du SI vers un sas de rapprochement, intégration à l'Active Directory. Images
`ghcr.io/chrraj7/s-aloha-{api,web,features,mcp,annuaire-demo}:v1.0.0` et `latest`.

**Réserves** : calibrages de la recherche (RAG-10) et du tri assisté (TRI-12) mesurés sur des
données fictives, à remesurer sur des données réelles ; inventaire WinRM (CFG-57) à valider sur
un Windows réel ; évaluations sur référentiels importés (F12, spécifiées) et agent
d'inventaire nomade (F13 phase 4) pas encore implémentés ; pas de démonstration en ligne ; `dotnet
format` absent de la CI ; gouvernance formelle à venir avec le deuxième contributeur régulier.

### Ajouté

- **Incidents** : un incident résolu sans réouverture est clos automatiquement après 10 jours
  ouvrés, au terme de la fenêtre de réouverture ; le déclarant et l'utilisateur affecté sont
  prévenus. Un incident cyber avec une déclaration réglementaire en cours n'est pas clos
  (INC-10).

- **Fonctionnalités optionnelles** : Administration › Fonctionnalités optionnelles montre le
  tri assisté des tickets, la CMDB assistée et le serveur MCP, leur conteneur et leurs
  dépendances, et les active ou les coupe ; la page Santé signale un conteneur perdu. Le
  journal d'audit indique l'origine de chaque modification (OPT-01 à OPT-08).

- **Conteneur des fonctionnalités optionnelles** : image `s-aloha-features` et profil
  `fonctionnalites` du compose (`FEATURES_URL`, `FEATURES_TOKEN`). Il accueillera le tri
  assisté des tickets et la CMDB assistée, que l'Admin active ensuite ; il n'en propose
  encore aucune (OPT-01, OPT-10).

- **Tri assisté des tickets, premier état** : le conteneur `features` propose désormais le tri
  assisté, que l'Admin active dans Administration › Fonctionnalités optionnelles. Après chaque
  enregistrement d'un incident Nouveau ou En cours, il propose une catégorie, un service et un
  groupe responsable, d'après les incidents résolus les plus proches du même périmètre, ainsi
  qu'un impact, d'après la criticité du service et des CI reliés. Chaque proposition porte son
  motif. L'affichage des propositions sur la fiche et à la saisie viendra ensuite (TRI-01,
  TRI-03, TRI-04, TRI-08).

- **Tri assisté des tickets, pannes probables** : quand au moins trois incidents ouverts d'un
  même périmètre se ressemblent, créés à moins d'une heure d'intervalle, ils forment une panne
  probable. Ils sont liés par le même service, le même CI relié ou, avec le service
  d'embeddings, une description proche. Les gestionnaires du périmètre en sont notifiés une
  fois, et chaque incident du groupe reçoit l'impact Élevé proposé. Le bandeau de la fiche
  viendra avec l'interface (TRI-05 à TRI-07).

- **Tri assisté des tickets, sur la fiche incident** : un encadré « Suggestions du tri assisté »
  montre, tant que l'incident est Nouveau ou En cours, une ligne par champ avec son motif et ses
  sources ; l'agent l'applique, la corrige ou la rejette. Un groupe responsable suggéré
  s'applique en escalade, au motif prérempli et modifiable. Un bandeau « Panne probable » réunit
  les incidents liés, propose de rattacher l'incident au parent et, à un gestionnaire, de
  déclarer ce parent incident majeur (TRI-07, TRI-09).

- **Tri assisté des tickets, à la saisie** : en déclarant un incident, dès 4 caractères de titre,
  un encadré « Suggestions » propose, sous les cas similaires, une catégorie, un service, un
  groupe responsable ou un impact, chacun avec son motif ; « Appliquer » remplit le champ, rien
  ne s'applique seul. Les incidents ouverts proches s'y affichent aussi, s'il y en a (TRI-02,
  TRI-11).

- **Tri assisté des tickets, réglages et mesure** : dans Administration › Fonctionnalités
  optionnelles, le tri activé montre ses réglages (nombre de voisins, seuils, fenêtre de
  corrélation, chaque suggestion activable à part), tracés au journal d'audit, et sa mesure
  par champ sur 30 et 90 jours : parts acceptées, corrigées, rejetées et laissées ; un champ
  surtout corrigé est signalé. Les suggestions appliquées à la saisie sont comptées et
  tracées avec l'origine « Tri assisté des tickets » (TRI-09, TRI-10, TRI-13).

- **Modèle de langage** (Administration › Fonctionnalités optionnelles) : réglage du modèle dont
  se sert la CMDB assistée, dans le SI ou hébergé hors du SI, au format de complétion de
  conversation (Ollama, vLLM, LocalAI, llama.cpp, offres hébergées). Un modèle hébergé se
  confirme explicitement, et la page rappelle alors en permanence que les données quittent le
  SI. Avant chaque envoi, adresses, noms d'hôte, numéros de série, comptes et courriels sont
  remplacés par des jetons ; la réponse est validée avant toute proposition. Un essai vérifie
  le modèle avec les réglages enregistrés, et chaque appel est tracé 90 jours, sans l'invite ni
  la réponse (OPT-20 à OPT-28).

- **CMDB assistée** (Configuration › CMDB assistée, fonctionnalité optionnelle) : un gestionnaire
  lance une analyse sur son périmètre ; le modèle de langage propose de **renommer** des CI selon
  la convention de nommage de leur type (Paramétrage › Convention de nommage), de **normaliser**
  l'écriture du système, du constructeur et du modèle, et de **reclasser** un CI dans le bon type.
  Chaque proposition se décide une à une ou par sélection, dans la file ou sur la fiche du CI,
  par les règles habituelles des CI ; rien n'est appliqué seul. Adresses, numéros de série et
  comptes ne sont jamais envoyés au modèle (CMA-01 à CMA-04, CMA-07, CMA-09).

- **CMDB assistée, fusion des doublons** : la tâche **Fusionner** repère les CI saisis deux fois
  (« srvpaie1 » et « SRV-PAIE-01 », par exemple). Le conteneur présélectionne lui-même les paires
  proches d'un même environnement, et le modèle ne juge que celles-ci, jamais toute la CMDB. Une
  paire rejetée n'est plus proposée. Dans la file, le gestionnaire garde le CI de son choix : les
  liens, les relations et les actifs du sas de l'autre lui sont reportés, et le doublon passe
  Retiré, motif « Fusionné dans … », tracé au journal des deux CI (CMA-05, CMA-06).

- **CMDB assistée, Relier et Criticité** : la tâche **Relier** propose les relations qui manquent
  (« Dépend de », « Héberge »…) entre des CI dont la description cite un autre CI ; la relation
  s'accepte dans la file, au besoin avec un autre type, et jamais vers soi-même ni en double. La
  tâche **Criticité** propose la criticité des applications qui n'en ont pas. Les six tâches de la
  CMDB assistée sont désormais disponibles au lancement d'une analyse (CMA-02, CMA-09).
- **CMDB assistée, aide au sas** : une tâche de découverte peut porter l'option « Analyser avec la
  CMDB assistée ». À sa fin, chaque actif laissé au sas reçoit un CI candidat ou un type pour sa
  création, avec son motif, sur la fiche de l'actif ; le gestionnaire le suit en un clic, en
  décide autrement ou le rejette. La décision reste celle du rapprochement (CMA-08).

- **CMDB assistée, réglages et mesure** : dans Administration › Fonctionnalités optionnelles,
  la CMDB assistée activée montre ses réglages (tâches proposées aux gestionnaires, nombre de CI
  au plus par analyse, paires au plus par requête, aide au sas), tracés au journal d'audit, et
  sa mesure par tâche sur 30 et 90 jours : parts acceptées, corrigées, rejetées et expirées,
  réponses non conformes du modèle, durée des appels et des analyses ; une tâche surtout
  rejetée est signalée. Une tâche retirée n'est plus proposée au lancement d'une analyse
  (CMA-10, CMA-12).

- **Serveur MCP** : jetons d'accès personnels, créés et révoqués dans Mes préférences
  (nom, durée de 7 à 90 jours, affichés une seule fois), listés et révocables par l'Admin ;
  ils n'ouvrent que la lecture, avec les droits du moment de leur titulaire (MCP-03, MCP-04).

- **Serveur MCP** : un assistant compatible MCP interroge S-Aloha en lecture, avec le jeton
  personnel et les droits de son utilisateur, sur `https://<adresse de S-Aloha>/mcp`. Six
  outils : recherche, fiche par sa référence (liens et commentaires compris), cas similaires,
  « Mon travail », impact d'un CI (dépendances, services, incidents et changements ouverts),
  propositions du tri assisté. Rien ne s'y écrit ; les textes saisis sont rendus comme des
  données ; 60 requêtes par minute et par jeton. Conteneur `mcp` (image `s-aloha-mcp`,
  profil `mcp` du compose), activé par l'Admin (MCP-01 à MCP-09).

- **Changement créé depuis un problème** (CHG-23) : « Créer un changement » sur la fiche d'un
  problème ouvre un changement qui reprend son titre et sa description, dans son périmètre, et
  relié au problème.

- **Conformité NIS 2** : les évaluations ouvertes dont on est le responsable apparaissent
  dans « Mon travail » de la console, jusqu'à leur validation.

- **Recherche** : le texte des pièces jointes d'un article publié, d'un problème établi ou d'un
  incident résolu est trouvé par la recherche et les cas similaires — texte brut, PDF à couche
  texte, Word, Excel et PowerPoint (docx, xlsx, pptx) et OpenDocument (odt, ods, odp),
  100 000 caractères au plus par fichier (RAG-12).

- **Niveaux de service** : la console des gestionnaires liste dans « Relances » les SLA en
  vigueur qui expirent dans les 30 jours, avec leur date d'expiration (SLM-24).

- **Problèmes** : l'historique du problème trace la réaffectation RACI d'une action corrective
  (RACI avant et après, auteur, date) ; une RACI inchangée n'écrit rien (SOC-20).

- **Sondes de santé de l'API** (O1) : `GET /health/live` (le processus répond) et
  `GET /health/ready` (la base aussi, 503 sinon), sans jeton et sans détail, pour Docker et
  Kubernetes ; healthcheck du service `api` dans `docker-compose.yml`.

- **Console : CI à vérifier** (CFG-15) : les CI En service dont la fiche n'a pas été vérifiée
  depuis 12 mois apparaissent dans Mon travail pour leur propriétaire (groupes compris) et
  dans Relances pour les gestionnaires de leur périmètre, avec la date de la dernière
  vérification ; compteurs des tuiles inclus.

- **HTTPS** (S2) : `docker-compose.https.yml` place un reverse proxy TLS (Caddy) devant
  S-Aloha : autorité interne, Let's Encrypt ou certificat fourni ; seuls les ports 80
  (redirection) et 443 sont publiés ; le cookie de session devient `Secure`
  ([exploitation § HTTPS](docs/reference/exploitation.md#https)).
- **LDAPS avec l'autorité de l'annuaire** (S2) : `Ldap:CaCertificatePath` désigne le fichier PEM
  de l'autorité qui a émis le certificat du contrôleur de domaine, pour la connexion et la
  découverte Active Directory. La validation du certificat et du nom n'est jamais désactivée
  ([exploitation § LDAPS](docs/reference/exploitation.md#ldaps)).

- **Indicateurs de conformité et de configuration** : écarts NIS 2 traités et évolution du score
  (NIS-30, NIS-31), disponibilité des services sous SLA (SLM-31), délais et abandons des
  améliorations (CSI-30 à CSI-32), usage et fraîcheur des articles (KB-30 à KB-32), délai de
  qualification et issue des déclarations (DRG-21, DRG-22) ; exactitude de la CMDB, CI les plus
  impliqués, CI orphelins (CFG-32 à CFG-34).

- **Indicateurs au tableau de bord** : délai de prise en charge et taux de réouverture des
  incidents (INC-31, INC-33) ; part des problèmes clos avec cause racine, récurrences après
  correctif et problèmes aux incidents les plus nombreux (PRB-33 à PRB-35) ; changements suivis
  d'un incident, délai d'autorisation et respect des créneaux (CHG-33 à CHG-35).

- **Pièces jointes** (SOC-25) : chaque fiche a un onglet « Pièces jointes » ; les fichiers
  (bureautique, texte, images) vont dans un stockage compatible S3, Garage en tête, réglé
  dans la console ; `docker-compose.yml` fournit un nœud Garage (profil `pieces-jointes`).

- **Notifications par courriel** (SOC-22) : chacun choisit, dans « Mes préférences », de
  recevoir ses notifications par courriel, au fil de l'eau ou en résumé quotidien, à
  l'adresse de son choix ; liens vers les fiches dès que l'adresse de l'interface est réglée
  (Administration › Messagerie et stockage).

- **Disponibilité mesurée** (SLM-21) : chaque mois, la fiche du SLA donne la disponibilité du
  service (heures de service sans incident majeur) face à sa cible ; un mois sous la cible
  alerte les gestionnaires et propose une amélioration.
- **Durabilité des améliorations** (CSI-15) : une amélioration réalisée porte une date de
  contrôle ; à cette date, le porteur confirme que le résultat tient, ou en ouvre une nouvelle.
- **Déclarations réglementaires** (DRG-08) : la fiche ne propose que les rubriques du régime
  (NIS 2 : gravité, indicateurs de compromission… ; RGPD : nature de la violation,
  conséquences probables…) et signale celles encore vides.

- **Configuration** (CFG-16, CFG-30) : attributs propres à chaque type de CI (processeurs et
  mémoire d'un serveur, version et éditeur d'une application…) ; import en masse de CI par
  un fichier CSV (Admin), tout ou rien, avec le rapport des lignes refusées.

- **Connaissances** (KB-13, KB-15, KB-16) : « utile / pas utile » sur un article publié (un
  vote par lecteur ; un article jugé peu utile remonte à son responsable) ; chaque
  publication est conservée en version, relisible sur la fiche ; quatre yeux : un
  gestionnaire ne publie pas un article dont il est le seul rédacteur (sauf Admin).

- **Problèmes sans activité** (PRB-32) : un problème ouvert sans analyse, action, commentaire
  ni modification depuis 30 jours remonte aux gestionnaires (Relances, notification).
- **Modèle standard suspendu** (CHG-27) : l'échec d'un changement Standard suspend son modèle
  jusqu'à la revue d'un gestionnaire (remise en service ou désactivation, motivée).

- **Incidents d'une même panne** (INC-16) : un incident se rattache à un incident parent ;
  résoudre le parent résout ses enfants avec la même résolution (encadré « Même panne »).
- **Attente prolongée** (INC-26) : un incident En attente depuis plus de 5 jours ouvrés
  remonte au responsable (console, notification) et aux gestionnaires (Relances).

- **Messagerie et stockage** (ADM-60 à ADM-63, [ADR-0020](docs/decisions/adr-0020-pieces-jointes-s3-et-smtp-configurables.md)) :
  nouvelle page Administration › Messagerie et stockage pour régler le serveur SMTP des
  courriels et le stockage objet compatible S3 (Garage) des pièces jointes, chacun avec un
  essai ; secrets chiffrés par le coffre, jamais réaffichés, modifications tracées ; état
  affiché dans la page Santé. Préalable aux courriels (SOC-22) et aux pièces jointes (SOC-25).

- **Reporting : onglet Demandes** (REP-60 à REP-63, indicateurs REQ-40 à REQ-43) : délai moyen
  de traitement, respect des délais, taux d'approbation et satisfaction moyenne, globalement
  et par modèle du catalogue ; avis par note ; demandes en retard, aussi en badge de l'onglet.

- **Demandes : tâches d'exécution, clôture, satisfaction** (REQ-24, REQ-25, REQ-11, REQ-32) :
  un modèle du catalogue porte ses tâches prédéfinies, créées sur la demande à l'approbation
  (onglet Tâches) ; une demande n'est satisfaite que ses tâches terminées ou annulées ; le
  demandeur confirme la clôture, sinon elle est automatique 5 jours ouvrés après la
  satisfaction ; enquête de satisfaction facultative (note de 1 à 5) une fois la demande close.

- **Fin du lot 2** (RAG-09, RAG-11, SOC-15, NIS-23, CSI-22, CFG-18) : cas similaires proposés
  dès la saisie du titre d'un incident ou d'une demande, et article ou problème relié en un
  clic depuis les cas similaires ; un enregistrement terminé ne se modifie que par un
  gestionnaire (un User le rouvre) ; exigences NIS 2 sans texte signalées à l'Admin ;
  améliorations proposées depuis plus de 30 jours signalées pour la revue du registre ;
  service « dégradé » quand un CI qui le supporte est hors service.

- **Incidents et problèmes** (INC-04, INC-05, INC-15, INC-17, PRB-07, PRB-20, PRB-22) : canal
  de signalement et utilisateur affecté (notifié de la résolution) ; un incident majeur se
  résout relié à un problème, et un incident majeur déjà résolu sans problème est signalé
  « problème à ouvrir » ; escalade vers un autre groupe motivée ; source du problème
  (réactif, à relier à un incident avant l'analyse, ou proactif) ; conclusion d'une analyse
  validée comme cause racine en un clic.

- **Demandes : bénéficiaire, contestation, requalification** (REQ-07, REQ-10, REQ-12) : le
  bénéficiaire vaut le demandeur par défaut ; une demande satisfaite se conteste dans les 5
  jours ouvrés, avec un motif, par le demandeur, le bénéficiaire ou un gestionnaire ; un
  besoin non standard se requalifie en changement ou en incident relié, la demande étant
  annulée avec ce motif.

- **Changements : conflit commenté et relances** (CHG-22, CHG-30 à CHG-32) : autoriser un
  changement en conflit de calendrier exige un commentaire de l'autorité (au CAB aussi) ; un
  changement planifié dont la fin est passée sans mise en œuvre, ou mis en œuvre depuis plus
  de 2 jours ouvrés sans clôture, est relancé (console du responsable et des gestionnaires,
  notification) ; part des changements urgents par mois au reporting.

- **Déclarations réglementaires des incidents de sécurité** (INC-40 à INC-44, DRG-01 à
  DRG-13, REP-44) : tout rôle marque un incident « sécurité » ; un gestionnaire le qualifie
  (incident important au sens de NIS 2, violation de données personnelles), ce qui crée une
  déclaration par régime retenu, avec ses échéances légales en heures calendaires (NIS 2 :
  alerte précoce 24 h, notification 72 h, rapport final un mois après ; RGPD : 72 h). Contenu
  complété par tous et figé à chaque envoi, motifs du retard RGPD, incident non clos tant
  qu'une déclaration est en cours. Échéances proches ou dépassées dans l'Urgent des
  gestionnaires et en notifications, respect des délais au reporting. Nouvelle entrée
  Conformité & réglementation › Déclarations.

- **Migrations en étape de déploiement** (O1) : option `--migrate` (applique les migrations
  et s'arrête) et réglage `Database:MigrateOnStartup` (vrai par défaut) ; l'API démarrée sans
  migrer refuse une base en retard. Le rattrapage des échéances SLA se fait en tâche de fond,
  visible dans Administration › Santé.

- **Découverte : inventaire WinRM** (CFG-57) : serveurs et postes Windows, en WS-Management
  sur HTTPS avec un compte de domaine ou local (NTLM) : système, constructeur, numéro de
  série, logiciels, services actifs, ports en écoute et flux réseau. **À valider sur un
  Windows réel** : testé contre un serveur WS-Management factice.

- **Découverte : flux réseau** (CFG-56) : l'inventaire SSH relève les connexions établies ;
  une connexion vers ou depuis un autre actif du sas propose « client Se connecte à serveur »
  (avec les ports vus), validée par le gestionnaire comme les relations d'hébergement.

- **Découverte : hyperviseurs et relations proposées** (CFG-54, CFG-55) : scans Proxmox VE
  (jeton d'API) et VMware vCenter (compte en lecture seule) — nœuds ou hôtes ESXi, machines
  virtuelles et conteneurs avec leur adresse MAC et leur système. La relation « hôte Héberge
  machine » est proposée dans le sas (vue Relations proposées) et n'entre dans la CMDB que si
  le gestionnaire l'accepte. Un certificat autosigné est retenu au premier contact, comme les
  clés SSH (Paramétrage › Découverte du réseau › Clés et certificats).

- **Découverte : inventaire SSH** (CFG-52, CFG-53) : nouveau type de scan pour les serveurs
  Linux et Unix, avec un compte SSH du coffre (mot de passe ou clé privée) sans droits
  d'administration : système, constructeur, logiciels installés, services actifs, ports en
  écoute, affichés sur la fiche de l'actif. La clé de chaque serveur est retenue au premier
  contact ; si elle change, l'identifiant n'est pas envoyé et l'hôte attend que l'Admin
  accepte la nouvelle clé (Paramétrage › Découverte du réseau › Clés d'hôte SSH).

- **Découverte : SNMP v3 et interfaces** (CFG-51) : un scan SNMP utilise une communauté v2c ou
  un utilisateur v3 du coffre (authentification SHA-2, chiffrement AES ; MD5 et DES refusés) et
  lit la table des interfaces des équipements (nom, état, débit, adresse MAC), affichée sur la
  fiche de l'actif. Le protocole SNMP passe par la bibliothèque SharpSnmpLib (licence MIT).

- **Découverte : empreinte passive** (CFG-49, CFG-50) : le balayage IP lit les bannières SSH
  et HTTP des ports ouverts (système, constructeur, type plus précis), affichées sur la fiche
  de l'actif ; le constructeur d'un équipement sans SNMP se déduit du préfixe de son adresse
  MAC, d'après le registre OUI de l'IEEE que l'Admin importe dans Paramétrage › Découverte du
  réseau › Constructeurs (OUI).

- **Paramétrage › Catégories** (ADM-50 à ADM-53, SOC-27) : liste des catégories d'incident
  et de problème tenue par les gestionnaires ; dès qu'une pratique en a une active, la
  catégorie se choisit dans la liste (l'API refuse une catégorie hors liste). Une catégorie
  utilisée se désactive au lieu de se supprimer. La console d'administration (A1) est complète.

- **Administration › Nettoyage des doublons** (ADM-40 à ADM-43) : doublons probables (même
  pratique, même périmètre, même titre aux accents et à la casse près, créés à 7 jours au
  plus) ; fusion qui reporte liens et commentaires sur l'enregistrement conservé, ou « pas un
  doublon ».

- **Administration › Utilisateurs et rôles** (ADM-10 à ADM-13) : membres des groupes AD de
  rôle lus dans l'annuaire, rôle effectif par périmètre et sa source, date de dernière
  connexion (seule donnée retenue, 13 mois), affectations de comptes sans accès signalées.

- **Administration › Santé et Journal d'audit** (ADM-20 à ADM-31) : état de la base, de
  l'annuaire, des embeddings, du coffre et des tâches de fond, version déployée ; journal
  d'audit de toutes les pratiques, filtrable par auteur, pratique, action, référence et
  période, exportable en CSV.

- **Observabilité** (O2) : journal JSON hors développement, identifiant de trace sur chaque
  ligne et dans l'en-tête `traceparent` des réponses ; traces et métriques OpenTelemetry
  (HTTP, PostgreSQL, annuaire, découverte, notifications) exportées si
  `OTEL_EXPORTER_OTLP_ENDPOINT` est défini.
- **Suppressions dans l'interface** (SOC-14, M8) : un Admin supprime un enregistrement, un
  problème compris, et un gestionnaire une analyse ou une action corrective, après une
  confirmation qui rappelle la référence et compte ce qui part avec (liens, commentaires,
  analyses, relations, accords…).

### Modifié

- **Image de l'API** : elle écoute aussi sur le port **8081**, port interne réservé au
  conteneur des fonctionnalités optionnelles ; ne pas le publier (OPT-11).

- **Mode démonstration** : le conteneur des fonctionnalités optionnelles démarre d'office, et
  le tri assisté des tickets y est activé avec un jeu d'essai fictif. Des incidents résolus
  lui servent de voisins, et une panne probable de quatre incidents ouverts montre le bandeau
  et la notification. Docker Compose 2.24 ou plus est requis (ADR-0009).

- **CMDB assistée, tâches par défaut** : mesurées sur un jeu d'essai de 55 CI avec un modèle exécutable dans le SI,
  Renommer, Reclasser et Criticité sont proposées par défaut ; Normaliser, Fusionner et Relier, sous 70 % de précision,
  sont coupées par défaut et s'activent dans Administration › Fonctionnalités optionnelles. Une normalisation d'un champ
  vide est désormais écartée (CMA-09, CMA-11).

- **Page de connexion** : ses quatre blocs présentent d'abord le tri assisté des tickets, la
  CMDB assistée et le serveur MCP, puis la console par rôle.

- **Demandes** : une demande approuvée ne passe En cours qu'avec un responsable désigné
  (REQ-13) ; une demande du catalogue le reçoit déjà de son modèle à l'approbation.

- **Recherche et périmètres** (RAG-13) : les résultats invisibles de l'utilisateur sont écartés
  avant le classement ; un utilisateur aux périmètres étroits reçoit toute la liste demandée,
  et non une liste écourtée.

- **Incidents majeurs** : un incident majeur déclaré sans responsable ne sort de
  « Nouveau » qu'avec un gestionnaire pour responsable ; la console le signale
  « Responsable à désigner » (INC-13).

- **Contribuer** : l'entrée de journal et la note du journal des versions d'une PR vont
  chacune dans leur propre fichier (`docs/archives/journaux/`, `changelog.d/`), si bien que
  deux PR ouvertes en même temps n'entrent plus en conflit sur ces fichiers.

- **Recherche** : le plancher de similarité passe de 0,5 à 0,47, calibré sur un jeu de
  requêtes (RAG-07, RAG-10) : davantage de bonnes réponses trouvées par le sens, sans
  réponse proposée aux requêtes qui n'en ont pas.

- **Recherche** : la similarité des vecteurs est calculée dans PostgreSQL par pgvector
  (index HNSW) au lieu de la mémoire de l'API ; la mémoire de l'API ne croît plus avec
  l'index, et tout processus qui lit la base voit le même index (ADR-0022, RAG-05).
- **Exigence** : pgvector 0.8.0 ou plus (parcours itératif de l'index) ; avec une version
  plus ancienne, la requête vectorielle est journalisée et la recherche reste lexicale.

- **Images de développement `edge`** : l'état de `main` est publié sur ghcr.io à chaque
  fusion (CI verte), et c'est désormais l'image par défaut des fichiers compose — `latest`
  datait du 2026-10-19. Les images des préversions 0.1.0 et 0.2.0, retirées, ne sont plus
  proposées. Mise à jour : `docker compose pull && docker compose up -d`.
- **Langage visuel v2** ([ADR-0021](docs/decisions/adr-0021-langage-visuel-v2-sombre-et-nouvel-embleme.md)) :
  **thème sombre par défaut** (le mode clair reste à un clic, et mémorisé), surfaces bleu nuit
  en couches, accent turquoise, angles adoucis, titres en Geologica et texte en IBM Plex Sans,
  contrastes des textes portés à 4,5:1 dans les deux thèmes. **Nouvel emblème** — un « S »
  hexagonal — dans la barre latérale, la page de connexion et le favicon.
- **Navigation** : une icône propre à chaque entrée de Paramétrage et d'Administration ;
  entrées compactes, Paramétrage et Administration au pied de la liste, et un menu
  **réductible** en rail d'icônes (menus volants au survol), mémorisé dans le navigateur.
- **Reporting en widgets** : tuiles d'indicateurs compactes, intertitres par thème, score de
  santé en jauge ; graphiques à la taille de leur carte, volumétrie et découverte en colonnes
  empilées (par semaine au-delà de 45 jours).
- **Réponses de l'API en DTO** (A2) : l'API ne renvoie plus ses entités internes, mais des
  objets de réponse explicites, de mêmes noms de champs ; les navigations internes (problème
  d'une analyse, données brutes de la découverte…) n'en sortent plus. Le contrat est figé par
  un test.

### Corrigé

- **Changements, demandes, amélioration** : le responsable (ou le porteur) d'un enregistrement
  engagé — changement autorisé, planifié ou mis en œuvre, demande en cours, amélioration
  validée ou en cours — n'est changé que par le responsable en place, un membre de son groupe
  ou un gestionnaire du périmètre. Un tiers ne se désigne plus pour mettre en œuvre, satisfaire
  ou engager à l'envoi suivant ; sans responsable, c'est un gestionnaire qui le désigne (CHG-07,
  REQ-25, CSI-11).

- **Incidents** : un incident parent dont un enfant est déjà résolu ou clos peut de nouveau
  changer de périmètre ; ses enfants terminés le suivent, avec leurs déclarations et leurs
  notifications, et seuls les enfants ouverts sont à détacher d'abord (INC-16, PER-07).

- **Incidents** : enregistrer la fiche d'un incident dont le service est hors catalogue
  n'efface plus ce service de la fiche, de la liste ni du reporting (SLM-10, INC-20).

- **Changements** : un changement Urgent mis en œuvre ne peut plus être renvoyé Normal, ce qui
  le clôturait sans revue post-implémentation (CHG-15). Un changement Urgent planifié pendant
  une période de gel qui devient Normal voit son créneau revérifié : le gel le refuse (CHG-25).

- **Changements** : modifier le type, le risque, les plans ou le créneau d'un changement
  Évalué efface les décisions du CAB déjà données ; une autorisation « CAB » porte toujours
  sur le contenu que les deux gestionnaires ont vu (CHG-20).

- **Amélioration continue** : une fois l'amélioration validée, sa valeur, son effort et sa
  priorité ne changent que par un gestionnaire ; la fiche les fige pour un utilisateur
  (CSI-12).

- **Problèmes** : le changement créé depuis une action corrective et l'article d'erreur connue
  créé depuis la fiche naissent dans le périmètre du problème ; un utilisateur de plusieurs
  périmètres n'est plus refusé (PRB-27, PRB-30, PER-04).

- **Résolution d'un incident parent** (INC-15, INC-16) : résoudre un parent résolvait aussi un
  enfant majeur sans problème relié, que sa résolution directe refusait. Cet enfant reste
  désormais ouvert ; la réponse de l'API le liste avec la raison (`unresolvedChildren`).

- **Échéance d'une demande d'un modèle sans délai cible** (REQ-22) : un User ne pouvait plus
  modifier l'échéance souhaitée d'une demande issue d'un modèle du catalogue sans délai cible ;
  seule l'échéance calculée d'un modèle à délai cible reste réservée aux gestionnaires.

- **Champs réservés aux gestionnaires sur une fiche** (INC-13, PER-06) : la case « Incident
  majeur », le commentaire sur un conflit de calendrier d'un changement et les champs de
  gestionnaire d'une déclaration réglementaire suivaient le rôle AD. Ils suivent désormais le
  rôle sur le périmètre de l'enregistrement, comme l'API : le gestionnaire d'un périmètre,
  User dans l'AD, déclare un incident majeur depuis la fiche ; un Manager AD simple User du
  périmètre ne voit plus la case active.

- **Connaissances, quatre yeux** (KB-03, KB-16) : un gestionnaire qui réécrit un article publié
  dont il est le seul rédacteur ne le republie plus seul ; l'article repasse en brouillon et un
  autre gestionnaire le republie ([#215](https://github.com/chrraj7/S-Aloha/issues/215)).

- **Référentiels sans périmètre à l'écran** (PER-13) : les boutons des modèles de changement
  standard, du catalogue de demandes, des périodes de gel et des fins de support, et la section
  **Paramétrage** du menu, suivaient le rôle de l'annuaire ; ils suivent désormais, comme l'API,
  le rôle de gestionnaire d'au moins un périmètre — un User de l'annuaire gestionnaire d'un
  périmètre les voit, un Manager de l'annuaire simple utilisateur partout ne les voit plus. Le
  référentiel NIS 2 reste à l'Admin.

- **Décisions de gestionnaire sur les fiches** (PER-06) : la revue et la demande d'archivage
  d'un article publié, la soumission à publication, le contrôle de durabilité d'une amélioration,
  la vérification d'un CI et le retrait de la pièce jointe d'un autre suivaient le rôle de
  l'annuaire ; ils suivent désormais, comme l'API, le rôle sur le périmètre de l'enregistrement.

- **Retrait d'un service** (SLM-16) : un service ne se retire plus tant qu'il porte un SLA En
  vigueur, un incident ou une demande ouverts ; le refus cite les références en cause. Un SLA
  ne continue plus d'alerter pour un service retiré.

- **CORS** : une origine de `Cors:AllowedOrigins` écrite avec une barre oblique finale est
  admise au lieu d'être refusée sans message (#239).

- **Incidents enfants** : un parent résolu en *Doublon* laisse ses enfants ouverts et les liste
  avec la raison, au lieu de les résoudre en *Doublon* sans lien vers l'incident conservé
  (INC-08, INC-16).

- **Configuration** : un User ne crée plus un CI directement au statut « Retiré », réservé au
  gestionnaire comme le retrait d'un CI existant (CFG-12).

- **Demandes requalifiées** : l'incident créé par la requalification d'une demande reçoit
  ses échéances SLA dès sa création (REQ-12, INC-21).

- **Demandes** : seuls le responsable de la demande (ou un membre du groupe responsable) et
  un gestionnaire la déclarent satisfaite (§ 4, REQ-25).

- **Incidents** (INC-27) : enregistrer la fiche d'un incident depuis l'interface n'efface plus
  son début constaté ; l'incident reste compté dans le temps moyen de détection (MTTD).

- **Demandes** : le bloc « Requalifier » paraît pour le gestionnaire du périmètre de la
  demande, et non plus selon le rôle de l'annuaire (REQ-12, PER-06).

- **Demandes** : changer l'objet, le service ou le bénéficiaire d'une demande approuvée ou en
  cours la renvoie à l'approbation ; une demande satisfaite ou close ne les change plus ; seuls
  le demandeur et un gestionnaire changent le bénéficiaire (REQ-04, REQ-07).

- **Changements** : seuls le responsable du changement et un gestionnaire le mettent en
  œuvre et le closent (§ 4 de la spécification).

- **Amélioration continue** : seuls le porteur et un gestionnaire engagent une amélioration
  et la déclarent réalisée ; l'engager exige un porteur (CSI-11).

- **Projets et registres réservés** : les boutons du chef de projet (business case, étapes,
  livrables, suppressions) et la création d'un service, d'un SLA ou d'une évaluation NIS 2
  suivent le rôle sur le périmètre, comme l'API, et non plus le rôle Active Directory
  (PER-06, PRJ-04).

- **Demandes** : une demande En cours ne perd plus son responsable par un simple
  enregistrement, et une contestation envoyée sans responsable est refusée ; le responsable
  se remplace, il ne se retire pas (REQ-13).

- **Projets** : la validation de fin d'étape est refusée sur un projet clôturé ou abandonné,
  et son bouton n'y est plus proposé (PRJ-07, PRJ-21).

- **Demandes** : enregistrer la fiche d'une demande dont le service est hors catalogue
  n'efface plus ce service ; la demande approuvée ne repart plus à l'approbation, et la
  contestation d'une demande satisfaite est de nouveau possible (REQ-04, REQ-10).

- **Incidents enfants** : la résolution d'un incident parent ne résout que ses enfants du
  même périmètre (INC-16, PER-07).

- **Notifications des déclarations réglementaires** (SOC-23, DRG-01) : quand un incident change
  de périmètre, les notifications de ses déclarations le suivent avec elles.

- **« Ouvrir un problème lié »** (INC-14) : le bouton de la fiche d'un incident échouait pour
  un utilisateur de plusieurs périmètres (« Choisir le périmètre de l'enregistrement. ») et,
  pour un Admin, créait le problème dans le périmètre par défaut ; le problème est désormais
  créé dans le périmètre de l'incident.
- **Qualification réglementaire d'un incident de sécurité** (INC-41, PER-06) : le formulaire
  « Qualifier » suivait le rôle de l'annuaire ; il suit désormais le rôle sur le périmètre de
  l'incident, comme l'API — un gestionnaire du périmètre le voit, un Manager de l'annuaire
  simple utilisateur de ce périmètre ne le voit plus.
- **Échéance d'une demande du catalogue** (REQ-22) : enregistrer la fiche d'une demande issue
  d'un modèle à délai cible était refusé à un User (« Seul un gestionnaire modifie
  l'échéance… »), et ramenait l'échéance à minuit pour un gestionnaire ; le même jour renvoyé
  par le formulaire garde désormais l'échéance calculée, heure comprise.
- **Graphiques du reporting** : un graphique affiché d'abord vide (« Aucune donnée sur la
  période »), ou réaffiché après « Voir les données », gardait une largeur de repli étirée à
  sa carte, avec des graduations agrandies ; il suit de nouveau la largeur de sa carte.
- **Rapport complet (PDF) du reporting** : le PDF ne contenait qu'une page, la hauteur d'un
  écran ; il déroule désormais tous les onglets (un par page), en thème clair et avec ses
  barres même quand le navigateur n'imprime pas les arrière-plans.
- **Mes préférences** : la page restait vide — l'appel des préférences de courriel était
  écrasé par celui de la session (même nom dans le client de l'API) et l'application
  s'interrompait à l'ouverture. Une **garde d'erreur** évite désormais toute page blanche :
  une page qui échoue affiche un message, et le menu reste utilisable.
- **Mode démonstration** : le chargement des données d'exemple s'arrêtait au premier
  problème, refusé par les règles des pratiques ajoutées depuis (problème relié à un incident
  avant l'analyse, CI relié avant l'évaluation d'un changement, autorisation par un autre que
  le demandeur, changement standard tiré d'un modèle, publication à quatre yeux, motif
  d'attente, valeur et effort d'une amélioration). Il charge de nouveau tout le jeu.
- **Import du registre OUI** (CFG-50) refusé en 413 : nginx limitait le corps des requêtes à
  1 Mo, quand `oui.csv` fait environ 4 Mo. La limite de `/api/` passe à 16 Mo (couvre aussi
  le texte du référentiel NIS 2, 5 Mo) ; un refus de taille par un proxy s'affiche clairement.
- **Utilisateurs et rôles** (ADM-10) et **synchronisation de l'annuaire** (découverte) en
  erreur 500 contre un Active Directory : les références que l'AD renvoie vers ses autres
  partitions (Configuration, zones DNS) sont désormais sautées.
- **Cookie de session** sans l'attribut `Secure` derrière un proxy TLS (Traefik, ingress) :
  nginx transmet le schéma reçu du proxy amont.
- Lignes hors JSON au démarrage (« Cannot load library libgssapi_krb5 ») : le chiffrement
  GSS de Npgsql est désactivé, sauf choix explicite dans la chaîne de connexion.

- **Fins de support** : la liste (`GET /api/discovery/end-of-life`) est de nouveau lisible par
  tous les utilisateurs, comme documenté ; elle exigeait le rôle Manager.

### Sécurité

- **Audit des dépendances de l'interface** : un avis haut ou critique bloque toujours le
  paquet livré ; sur l'outillage de build et de test, une exception datée, un avis à la
  fois, peut attendre une version corrigée.

- **Preuves d'une évaluation NIS 2** (PER-08, NIS-08) : une preuve n'est décrite (référence,
  titre, lien) que si le lecteur voit l'enregistrement désigné dans son périmètre actuel ;
  ailleurs, elle compte sans être décrite (« Enregistrement d'un autre périmètre »), dans le
  questionnaire comme dans l'export, et ne se retire pas.

- **Synthèse NIS 2 et service dégradé** (PER-08, NIS-14, NIS-15, CFG-18) : l'action liée à un
  écart et le CI en cause d'un service dégradé ne sont décrits que dans les périmètres de
  l'appelant ; ailleurs, ils comptent sans référence ni lien (« Action d'un autre
  périmètre », « CI d'un autre périmètre »).

- **Mot de passe du compte de service de l'annuaire hors de `docker-compose.yml`** (S1) : il
  se fournit par l'environnement (`LDAP_BIND_PASSWORD`), comme les autres secrets ; hors
  développement, l'API refuse de démarrer s'il est vide, un bind sans mot de passe étant
  anonyme. Une installation lancée avec le seul `docker-compose.yml` doit désormais fournir
  cette variable ; la démonstration ne change pas.

- **CORS limité aux origines configurées** (S3) : l'API n'accepte plus les requêtes de
  n'importe quelle origine. `Cors:AllowedOrigins` liste les origines externes admises ; vide
  par défaut, ce qui suffit au frontend fourni (même origine, par nginx).

- **Clôture des incidents** (INC-10) : seul un gestionnaire du périmètre clôt un incident
  résolu ; un User le résout ou le rouvre, mais sa demande de clôture est refusée (403).

- **Déclarations réglementaires et périmètres** (DRG-01, PER-07) : quand un incident change de
  périmètre, ses déclarations le suivent ; une déclaration ne change plus seule de périmètre.

- **Découverte et périmètres** (PER-05, PER-06, PER-07, CFG-41) : un actif rapproché d'un CI
  déplacé depuis vers un autre périmètre ne met plus ce CI à jour ; il repasse au
  rapprochement dans son seul périmètre, et le sas ne renvoie le CI rapproché (liste, fiche
  de l'actif) que s'il est visible du gestionnaire.

- **Incidents enfants et périmètres** (PER-07, INC-16) : un incident rattaché à un parent ne
  change plus de périmètre ; on le détache d'abord de son parent, puis on le déplace.

- **Exports CSV de l'interface** (REP-08, inventaire, synthèse de conformité) : une cellule
  qui contient un retour chariot est mise entre guillemets, comme dans l'export du journal
  d'audit ; elle reste une seule cellule à l'ouverture dans le tableur.

- **Incidents parents et périmètres** (PER-07, INC-16) : un incident qui a des enfants
  rattachés ne change plus de périmètre ; on détache d'abord ses enfants, puis on le déplace.

- **Relations proposées par la découverte** (CFG-55, PER-05, PER-07) : une proposition ne
  décrit que les CI visibles de l'appelant, et ne s'accepte que si ses deux CI sont encore au
  périmètre de la proposition ; un CI déplacé entre deux scans ne se relie plus depuis
  l'ancien périmètre.

- **Aucun secret d'exemple dans `docker-compose.yml`** (S1) : le mot de passe PostgreSQL, la
  clé JWT et la clé du coffre se fournissent par l'environnement (`POSTGRES_PASSWORD`,
  `JWT_KEY`, `DISCOVERY_VAULT_KEY`, par exemple `docker compose --env-file …`) ; les valeurs
  d'exemple ne restent que dans `docker-compose.demo.yml`. Une installation lancée avec le
  seul `docker-compose.yml` doit désormais fournir ces trois variables.

- **LDAPS avec l'autorité de l'annuaire** (S2) : le certificat du contrôleur de domaine doit
  porter l'usage « authentification serveur », comme avec la validation du système
  ([exploitation § LDAPS](docs/reference/exploitation.md#ldaps)).

- **Contrôles des pull requests** : une PR prouve son changement par un test qui échoue sans
  lui (job Preuve), ne peut ni retirer ni désactiver de test (Garde-fous), et ses dépendances
  ajoutées comme ses workflows sont analysés ; une CI rouge sur `main` ouvre une issue
  `main-rouge`. Deux injections par expression corrigées dans les workflows de publication
  d'images.

- **Changement autorisé modifié par un gestionnaire** (CHG-07, CHG-20, CHG-21, CHG-22) : la
  modification revient à l'évaluation quand elle est faite par le demandeur, quand le
  changement relève du CAB (Normal à risque Élevé) ou quand le nouveau créneau crée un conflit
  sans commentaire de l'autorité ; sinon, elle vaut autorisation au nom du gestionnaire qui
  l'a faite, et non plus de celui qui avait autorisé la version précédente.
- **Exports CSV : cellules neutralisées** (ADM-31, REP-08, inventaire, synthèse de conformité) :
  une valeur texte qui commence par `=`, `+`, `-`, `@`, une tabulation ou un retour chariot
  est précédée d'une apostrophe, pour que le tableur la lise comme du texte ; les nombres
  restent des nombres.
- **Référentiels sans périmètre** (PER-13) : périodes de gel, modèles de changement standard,
  catalogue de demandes, fins de support et catégories se tiennent en Admin ou en gestionnaire
  d'au moins un périmètre, selon le rôle par périmètre et non plus selon le groupe AD (ADR-0014
  D4). Un compte du groupe AD Manager affecté User partout n'y écrit plus ; un User AD
  gestionnaire d'un périmètre y écrit.
- **Notifications d'un enregistrement déplacé** (SOC-23, PER-07) : quand un enregistrement
  change de périmètre, ses notifications le suivent ; elles se lisent selon le nouveau
  périmètre, dans la cloche comme dans le résumé par courriel.
- **Historique d'un enregistrement** (SOC-20) : il suit désormais la visibilité de la fiche
  (PER-05) ; l'historique des périmètres et des paramètres est réservé à l'Admin.
- **Jeton de session en cookie HttpOnly** (S5) : le jeton n'est plus lisible par les scripts
  de la page ; cookie `SameSite=Strict`, `Secure` en HTTPS, protection CSRF par l'en-tête
  `X-S-Aloha`, déconnexion côté serveur ; nginx sert une politique de sécurité du contenu
  (CSP) et `X-Content-Type-Options`.
- **CSP resserrée** : les polices sont servies par l'application ; la politique n'autorise
  plus aucun domaine externe pour les styles et les polices (`style-src 'self'`,
  `font-src 'self'`).

### Mise à jour

- **Images** : les fichiers compose prennent désormais la dernière version publiée (`latest`)
  par défaut, et non plus `edge` ; `S_ALOHA_VERSION=v1.0.0` fige cette version,
  `S_ALOHA_VERSION=edge` suit `main`. Une installation qui suivait `edge` vérifie les
  consignes ci-dessous, celles des secrets d'abord (S1 : `POSTGRES_PASSWORD`, `JWT_KEY`,
  `DISCOVERY_VAULT_KEY`, `LDAP_BIND_PASSWORD`).

- **Image PostgreSQL** : `pgvector/pgvector:0.8.7-pg16` remplace `postgres:16-alpine`. Une
  base créée par l'ancienne image se sauvegarde puis se restaure (ou ses index se
  reconstruisent par `REINDEX DATABASE`) : le tri du texte diffère entre Alpine et Debian
  ([exploitation § Recherche](docs/reference/exploitation.md#recherche)). Un PostgreSQL
  géré doit proposer l'extension `vector`.

- **Dernière connexion (ADM-12)** : la migration `LastLogins` crée une table (compte, date) ;
  à mentionner au registre des traitements de l'organisation.
- **Pièces jointes** : la migration `Attachments` ajoute la table `Attachments`. Activer le
  stockage dans la console (exploitation, § Pièces jointes et courriels). Un proxy placé devant
  `web` doit admettre des requêtes à la taille des pièces jointes.
- **Courriels** : la migration `MailNotifications` ajoute la table `MailPreferences` et la
  colonne `MailSettings.PublicUrl`. Renseigner l'adresse de l'interface pour des liens
  dans les courriels.
- **Améliorations et déclarations** : la migration `Lot3Fin` ajoute neuf colonnes.
- **Dépôt et images** : le dépôt est désormais `github.com/chrraj7/S-Aloha` et les images
  `ghcr.io/chrraj7/s-aloha-*` ; les anciennes adresses redirigent, mais un `docker-compose.yml`
  copié avant ce changement est à mettre à jour.
- **Configuration** : la migration `ConfigurationLot3` ajoute la colonne `ConfigurationItems.Attributes`.
- **Connaissances** : la migration `KnowledgeLot3` ajoute deux tables et trois colonnes. Les
  articles déjà publiés sont en version 0 jusqu'à leur prochaine publication. Un gestionnaire
  qui rédige seul un article le fait désormais publier par un autre gestionnaire ou un Admin.
- **Changements** : la migration `ProblemChangeLot3` ajoute six colonnes aux modèles standard.
- **Incidents** : la migration `IncidentParent` ajoute la colonne `Incidents.ParentId`.
- **Messagerie et stockage** : la migration `PlatformSettings` ajoute deux tables de réglages.
  Rien n'est activé : régler et essayer dans la console. Les secrets dépendent de
  `Discovery:VaultKey`, qui doit donc être fixée.
- **Demandes** : la migration `RequestTasksSatisfaction` ajoute deux tables (tâches du modèle et
  de la demande) et quatre colonnes.
- **Incidents et problèmes** : la migration `IncidentProblemLot2` ajoute sept colonnes ; les
  problèmes existants sont proactifs (aucun n'est bloqué après coup), les nouveaux réactifs
  par défaut.
- **Demandes** : la migration `RequestContestRequalify` ajoute deux colonnes facultatives.
- **Changements** : la migration `ChangeFollowUps` ajoute deux colonnes facultatives.
- **Déclarations réglementaires** : la migration `RegulatoryNotifications` ajoute sept colonnes
  facultatives aux incidents et une table.
- **Proxy amont** : un second nginx devant S-Aloha (ingress-nginx par exemple) garde sa propre
  limite de 1 Mo ; la porter à 16 Mo (`nginx.ingress.kubernetes.io/proxy-body-size: 16m`) pour
  les imports. Traefik n'en impose pas par défaut.
- **WinRM (CFG-57)** : activer WinRM en HTTPS (port 5986) sur les hôtes à inventorier et
  placer le compte de découverte dans « Remote Management Users ». Aucune migration.
- **Hyperviseurs (CFG-54)** : la migration `Hypervisors` ajoute une colonne (clés existantes :
  « ssh ») et une table ; créer un jeton Proxmox (rôle PVEAuditor) ou un compte vCenter en
  lecture seule.
- **Inventaire SSH (CFG-52)** : la migration `SshInventory` ajoute deux colonnes et deux tables ;
  créer un compte SSH dédié, sans sudo, sur les serveurs à inventorier.
- **SNMP v3 (CFG-51)** : la migration `SnmpV3Interfaces` ajoute trois colonnes facultatives ;
  les communautés v2c et les tâches existantes restent valables.
- **Constructeurs (CFG-50)** : la migration `PassiveFingerprint` crée une table vide ; pour
  en profiter, importer `oui.csv` (https://standards-oui.ieee.org/oui/oui.csv) en Admin.
- **Catégories (ADM-52)** : la migration `Categories` reprend les catégories déjà saisies sur
  les incidents et les problèmes ; dès lors, une catégorie se choisit dans cette liste. La
  relire dans Paramétrage › Catégories pour désactiver les variantes indésirables.
- **Session (S5)** : chacun se reconnecte une fois. Un script qui appelait
  `POST /api/auth/login` et lisait `token` dans la réponse ajoute `"returnToken": true` à sa
  requête. Derrière un reverse proxy TLS, transmettre `X-Forwarded-Proto` pour un cookie
  `Secure`.

## Étape du 2026-10-19 (ex-préversion 0.2.0)

Toutes les pratiques sortent du stade MVP ; la configuration gagne le portefeuille
applicatif, les actifs matériels et la découverte automatique du réseau ; l'API se durcit
(secrets d'exemple refusés, audience du jeton, annuaire injoignable signalé). **Lire la
section Mise à jour avant d'installer** : migrations de base, nouveaux secrets à fournir.

### Ajouté

- **CMDB augmentée et découverte automatique** (chantier F13) : la fiche d'un CI porte son
  identification technique (IP, MAC, système), le **portefeuille applicatif** (code,
  direction, propriétaire métier, responsable DSI, criticité, RTO / RPO, RGPD, NIS 2, cycle
  applicatif) et les **actifs matériels** (constructeur, modèle, numéro de série, garantie,
  fin de support). **Découverte** par balayage IP, SNMP v2c et annuaire Active Directory,
  planifiée par tâche (fréquence, fenêtre horaire) ; les équipements trouvés attendent dans
  un **sas de staging** où ils sont rapprochés des CI (numéro de série, MAC, nom d'hôte, IP),
  créés en CI ou ignorés ; actifs inconnus (Shadow IT) signalés. **Coffre d'identifiants**
  chiffré (communautés SNMP, comptes de domaine), **référentiel des fins de support**,
  **rapport d'inventaire** exportable, onglet **Configuration & inventaire** du tableau de
  bord, bloc du sas dans la console des gestionnaires (CFG-39 à CFG-48, REP-50 à REP-53).

- **Projets sort du MVP**, dernière pratique : PRJ-22 (prévision de la date de fin) et PRJ-34
  (console) sont en place. **Toutes les pratiques ont quitté le stade MVP** ; la mention
  disparaît du README et de la cartographie.

- **Projets** : **date de fin prévue** (vélocité des sprints, phases planifiées ou avancement),
  comparée à la tolérance de délai (PRJ-22) ; **console** : projets à valider, projets hors
  tolérance ou à jalons en retard à relancer, mes projets (PRJ-34). La console affiche aussi
  les demandes en retard, que l'API fournissait déjà (REQ-30).

- **Changements sort du MVP** : toutes les règles listées pour sa sortie sont en place
  (CHG-14 à CHG-16, CHG-20, CHG-21, CHG-24 à CHG-26) ; la mention **(MVP)** disparaît du
  README et de la cartographie. Un changement Standard exige un modèle standard ; les CI
  concernés d'un modèle restent à venir.

- **Gouvernance des changements** : un changement normal à risque élevé est autorisé par le
  **CAB** — deux gestionnaires distincts approuvent, un rejet motivé suffit (CHG-20) ; **périodes
  de gel** sur le calendrier, où seul un changement urgent se planifie (CHG-25) ; **modèles de
  changement standard** : un changement Standard se crée depuis un modèle actif, dont il reprend
  les plans et le risque (CHG-26). Migration `ChangeCabFreezeModels`.

- **Changements** : dates réelles exigées pour la mise en œuvre et la clôture, dépassement de
  la fin planifiée signalé (CHG-14) ; revue post-implémentation exigée pour clore un changement
  urgent ou échoué (CHG-15) ; un changement normal ou urgent s'évalue avec au moins un CI
  relié (CHG-16) ; le demandeur n'autorise pas son propre changement, sauf l'Admin (CHG-21).
  Migration `ChangeActualDatesReview`.

- **Demandes sort du MVP** : toutes les règles listées pour sa sortie sont en place (REQ-09,
  REQ-20 à REQ-23, REQ-30, REQ-31) ; la mention **(MVP)** disparaît du README et de la
  cartographie. Le modèle reste facultatif (demande libre possible) ; les tâches (REQ-24,
  REQ-25) restent au lot 3.

- **Catalogue de demandes** (REQ-20) : les gestionnaires tiennent des modèles (objet, service,
  approbation requise, délai cible, groupe d'exécution) ; une demande se crée depuis un modèle,
  qui en donne l'objet et le service. Un modèle **pré-approuvé** crée la demande Approuvée
  (REQ-21) ; l'**échéance** est calculée à l'approbation en heures de service et seul un
  gestionnaire la modifie (REQ-22) ; le **groupe d'exécution** devient responsable (REQ-23).
  **Demandes en retard** marquées, relancées et listées dans la console (REQ-30). Migration
  `RequestCatalog`.

- **Incidents sort du MVP** : toutes les règles listées pour sa sortie sont en place (INC-07,
  INC-11, INC-13, INC-20 à INC-22, INC-24, INC-25) ; la mention **(MVP)** disparaît du README
  et de la cartographie.

- **Incidents** : le responsable d'un incident majeur doit être gestionnaire du périmètre de
  l'incident, vérifié dans l'annuaire (INC-13) ; **état SLA** de chaque incident (en risque,
  dépassé, suspendu, respecté…) sur la fiche et dans le registre, et incidents en risque ou
  hors délai dans le groupe Urgent de la console du responsable et des gestionnaires (INC-24).

- **Niveaux de service et Amélioration continue sortent du MVP** : toutes les règles listées
  pour leur sortie sont en place (SLM-04, SLM-10, SLM-13, SLM-14, SLM-20, SLM-22 à SLM-24 ;
  CSI-10, CSI-12, CSI-20, CSI-21, CSI-23) ; la mention **(MVP)** disparaît du README et de
  la cartographie. Le respect d'un SLA est mesuré ; sans cible de conformité renseignée, il
  ne déclenche pas d'alerte. La disponibilité mesurée (SLM-21) reste au lot 3.

- **Respect des SLA mesuré** (SLM-20) : part mensuelle des incidents du service résolus dans
  le délai, par priorité, sur la fiche du SLA et par `GET /api/agreements/{id}/compliance` ;
  **cible de respect** facultative sur le SLA. Un mois achevé sous la cible **alerte** les
  gestionnaires et **propose une amélioration** reliée au SLA (SLM-23, CSI-20). Migration
  `AgreementComplianceTarget`.

- **Heures de service** : chaque service porte ses jours ouvrés, sa plage horaire, ses jours
  fériés et son fuseau ; les échéances SLA des incidents s'y comptent (SLM-14, INC-22).
  **Attente motivée** : passer un incident En attente exige un motif (utilisateur,
  fournisseur, changement) ; l'horloge SLA s'arrête pendant l'attente et les échéances en
  sont prolongées à la reprise (INC-07, INC-22). Migration `ServiceHoursOnHold`.

- **Service du catalogue** sur les incidents, problèmes et demandes : choisi dans une liste au
  lieu d'un texte libre, son nom recopié pour l'affichage et le reporting ; l'échéance SLA de
  l'incident suit ce service (SLM-10, INC-20) ; un service retiré ne se choisit plus pour un
  nouvel enregistrement ni un nouveau SLA (SLM-15). Migration `ServiceCatalogLinks` : les
  anciens libellés égaux au nom d'un service du catalogue y sont rattachés.

- **Niveaux de service** : un SLA dont la validité est passée **expire** de lui-même, les
  gestionnaires sont prévenus (SLM-04) ; **délais de prise en charge** P1 à P4 dans le SLA et
  échéance de prise en charge sur l'incident (SLM-13) ; **revue de SLA** : constats et
  décisions enregistrés, prochaine revue reportée de 12 mois (SLM-22). Migration
  `AgreementReviewResponse`.

- **Conformité NIS 2 sort du MVP** : toutes les règles listées pour sa sortie sont en place
  (NIS-08, NIS-09, NIS-14, NIS-16, NIS-17, NIS-18) ; la mention **(MVP)** disparaît du README
  et de la cartographie. Les preuves se relient aux enregistrements ; les pièces jointes
  suivront avec SOC-25.

- **Conformité NIS 2 — preuves et comparaison** : chaque réponse porte ses **preuves**,
  enregistrements désignés par leur référence (changement, article, CI…), reprises dans
  l'export (NIS-08 ; pièces jointes à venir avec SOC-25) ; onglet **Comparaison** avec une
  autre évaluation du même périmètre : évolution des scores par pilier, objectif et
  thématique, exigences dont la réponse a changé (NIS-09). Migration `AssessmentEvidence`
  (nouvelle table).

- **Conformité NIS 2** : la synthèse montre pour chaque écart l'action d'amélioration liée et
  son statut (NIS-14) ; date de la prochaine évaluation (12 mois après la validation par
  défaut), relance du pilote à l'échéance et entrée « À renouveler » dans la console des
  gestionnaires (NIS-16) ; **export CSV de la synthèse** pour les auditeurs (NIS-17).
  Migration `AssessmentNextDate` (une colonne nulle).

- **Problèmes** : rouvrir un problème résolu ou clos exige un motif (PRB-10) ; une action
  corrective n'est déclarée terminée que par son approbateur (A) ou un gestionnaire, son
  responsable (R) demande l'approbation, l'A est notifié (PRB-25) ; **créer un changement
  depuis une action** : titre et description repris, changement rattaché à l'action et relié
  au problème (PRB-27, CHG-23). Migration `ProblemReopenActionApproval` (colonnes nulles).

- **Configuration sort du MVP** : toutes les règles listées pour sa sortie sont en place
  (CFG-12 à CFG-15, CFG-20 à CFG-22) ; la mention **(MVP)** disparaît du README et de la
  cartographie.

- **Configuration** : vérification d'un CI par son propriétaire ou un gestionnaire, relance
  au propriétaire d'un CI En service non vérifié depuis 12 mois (CFG-15) ; services touchés
  par un CI et par ses CI en aval (CFG-21) ; onglet **Impact** de la fiche d'un changement
  (CFG-20) ; CI passé Hors service notifié aussi aux responsables des services touchés
  (CFG-22). Migration `CiVerification` (deux colonnes nulles).

- **Amélioration continue** : source de chaque amélioration et enregistrement d'origine
  relié (CSI-10) ; valeur et effort notés à la validation, priorité calculée (CSI-12) ;
  amélioration en retard relancée à son porteur (CSI-21) ; **récurrence après correctif** :
  un nouvel incident relié à un problème résolu ou clos alerte les gestionnaires et propose
  une amélioration reliée (PRB-23, CSI-20).

- **Connaissances sort du MVP** : toutes les règles listées pour sa sortie sont en place
  (KB-10, KB-11, KB-12, KB-17, KB-20, KB-21) ; la mention **(MVP)** disparaît du README et
  de la cartographie. RAG-10 (calibrage de la recherche), en attente d'un jeu de requêtes
  réelles, ne la conditionne pas (décision du 2026-10-13).

- **Notifications datées** (SOC-21) : relevé périodique (15 minutes, `Notifications:IntervalMinutes`) — SLA en risque → responsable ; SLA dépassé et incident P1 → responsable et gestionnaires (escalade, INC-18) ; veille d'une mise en œuvre → responsable du changement ; action corrective en retard → R, A et gestionnaires ; revue d'article échue → responsable ; SLA expirant dans 30 jours → gestionnaires, revue de SLA échue → propriétaire du service. Un même événement n'est notifié qu'une fois.

- **Notifications dans l'application** (SOC-21, SOC-23) : cloche avec compteur des non lues ;
  toute affectation notifie le nouveau responsable (ou son groupe) ; décisions attendues →
  gestionnaires du périmètre (demande soumise, changement évalué, amélioration proposée,
  article soumis, incident majeur) ; décisions rendues → demandeur (approbation, rejet,
  autorisation, publication, validation, problème qualifié ou clos, incident résolu) ;
  action corrective affectée → son R et son A. Jamais pour un enregistrement que le
  destinataire ne voit pas, jamais à l'auteur de l'événement.

- **Commentaires** (SOC-24) : onglet « Commentaires » sur chaque fiche ; un commentaire est
  public (lu par le demandeur) ou note de travail (lue et écrite par ceux qui traitent
  l'enregistrement, jamais par le demandeur qui n'est pas intervenant) ; retrait par l'auteur
  ou un Admin.

- **Conformité NIS 2 — version du référentiel** (NIS-18) : chaque évaluation enregistre la
  version du ReCyF évaluée ; à la validation, ses exigences applicables sont figées, et une
  nouvelle version embarquée ne change ni son questionnaire, ni son score, ni la synthèse du
  reporting ; la rouvrir la réaligne sur la version en vigueur.

- **Administration › Périmètres** (Admin) : liste des périmètres (supprimés grisés et
  restaurables), création, fiche avec renommage, enregistrements rattachés par pratique,
  affectations d'utilisateurs ou de groupes AD choisis dans l'annuaire (Manager ou User),
  suppression douce et suppression définitive quand rien n'y est rattaché (PER-01, PER-02,
  PER-12). L'étape 6 du lot 1 est terminée.
- **Périmètres — vues transverses** (lot 1, étape 6) : un lien vers un enregistrement d'un
  autre périmètre reste visible mais masqué ; la console, le reporting, la recherche et les
  cas similaires se limitent aux périmètres de l'utilisateur, le pilotage de la console aux
  périmètres qu'il gère ; filtre « Périmètre » dans la console et le reporting (PER-08,
  PER-09).

- **Périmètres — droits et visibilité** (lot 1, étape 6, deuxième partie) : chacun voit les
  enregistrements de ses périmètres (plus le catalogue des services et les articles publiés)
  et crée dans l'un d'eux (choix proposé dès qu'il en a plusieurs) ; les décisions de
  gestionnaire exigent d'être Manager du périmètre de l'enregistrement, et le rôle par
  périmètre prime sur le rôle AD ; déplacer un enregistrement exige d'être gestionnaire des
  deux périmètres, et se trace au journal. Un compte sans affectation garde son rôle AD sur
  « Organisation » (PER-03 à PER-07, PER-10 amendé).

- **Connaissances au-delà du MVP** : contenu rendu en **Markdown** sans HTML brut (onglet
  Lecture, KB-10) ; date de revue fixée à un an à la publication (KB-11) ; article
  d'erreur connue créé depuis le problème, puis proposé à l'archivage quand le problème est
  corrigé (PRB-30, KB-12) ; utilisation de l'article (incidents et demandes reliés, KB-14) ;
  revue confirmée par le responsable ou archivage demandé (KB-17) ; archiver et réactiver
  réservés aux gestionnaires (KB-18) ; brouillon soumis à publication, qui remonte dans les
  décisions des gestionnaires (KB-21).

- **Périmètres — modèle et administration** (lot 1, étape 6, première partie) : périmètres
  (direction, site, entité) avec suppression douce, restauration et suppression définitive
  contrôlée ; affectations d'utilisateurs ou de groupes AD avec le rôle Manager ou User ;
  compteurs par pratique ; tout tracé au journal d'audit. À la mise à niveau, chaque
  enregistrement est rattaché au périmètre « Organisation » : les droits sont inchangés
  (PER-01, PER-02, PER-10 à PER-12).

- **Reporting** : tableau de bord à onglets — synthèse globale avec score de santé expliqué,
  incidents, problèmes, changements et projets, conformité et métriques ; filtres période
  (7, 30, 90 jours, 12 mois, personnalisée) et service ; badges d'alerte sur les onglets ;
  export CSV de l'onglet actif (Excel) et PDF de tous les onglets (règles REP).
- **Incidents** : échéance de résolution tirée du SLA en vigueur du service (INC-21,
  partiel), résolution au premier contact (INC-23), début constaté et MTTD (INC-27).

- **Projets** (gestion de projet, ADR-0015) : la méthode — Scrum, Kanban, Cycle en V,
  PRINCE2 ou hybride — active les composants du projet (backlog, sprints et burndown,
  tableau, phases ou étapes, jalons, livrables, risques, incidents projet, business case,
  tolérances). Le chef de projet crée et conduit, un gestionnaire valide le lancement ;
  synthèse d'avancement et alertes de tolérance. Nouvelle section de menu **Projets**
  (repère vert) entre Pratiques et Conformité & réglementation.

- **Groupes AD dans le jeton** (lot 1, étape 5) : un incident, une demande, un changement,
  une amélioration ou une action confiés à un groupe AD apparaissent dans « Mon travail »,
  « Assignés à moi » et « Mes actions » de chacun de ses membres ; un membre du groupe
  désigné R ou A d'une action en a les droits (SOC-10, PRB-26 — résout M3).

- **Navigation** : section **Conformité & réglementation** (repère violet, tous les rôles)
  entre Pratiques et Paramétrage ; « Conformité NIS 2 » y passe sous le libellé « NIS 2 »,
  la section Pratiques ne garde que les 8 pratiques ITIL. Sections repliables (sauf
  Pilotage), choix mémorisé dans le navigateur ; la section de la page ouverte reste dépliée.

- **Conformité NIS 2** : évaluation au Référentiel Cyber France de l'ANSSI (catégorie
  d'entité, questionnaire noté 0 à 3, scores par thématique, objectif et pilier, maturité,
  écarts, actions d'amélioration) ; structure du référentiel embarquée, texte des exigences
  importé par l'administrateur (ADR-0012). Première entrée de la section Paramétrage.
- **Recherche hybride** (mots et sens) : bloc « Chercher d'abord » dans les connaissances,
  « Cas similaires » sur les fiches incident et problème, Administration › Index de
  recherche ; modèle `bge-m3` dans le nouveau service `embeddings` (facultatif, environ
  1,2 Go téléchargés au premier démarrage) ; sans lui, recherche plein texte (ADR-0013).
- Configuration : vue d'impact d'un CI, amont et aval, transitive (#30).
- Changements : détection des conflits au calendrier, deux changements non rejetés sur un
  même CI et des créneaux qui se chevauchent (#29).
- **Historique** sur chaque fiche : journal d'audit des créations, champs modifiés
  (ancienne et nouvelle valeur), transitions, suppressions et liens, avec auteur et date ;
  conservé 3 ans (SOC-20).
- **Transition forcée** par un administrateur, hors du cycle de vie, avec un motif
  obligatoire tracé à l'historique (SOC-05).

- **Droits et statuts — étape 4 du lot 1** :
  - Incidents : réouverture encadrée — fenêtre de 10 jours ouvrés, motif obligatoire (à
    renouveler à chaque réouverture), compteur `ReopenCount` (INC-11) ; caractère majeur
    déclaré ou retiré par un Manager seulement, priorité forcée P1, responsable nominatif
    (pas un groupe) désigné par un Manager (INC-13).
  - Demandes de service : statut **Annulée** (final), annulation réservée au demandeur ou
    à un Manager, date `CancelledAt` tracée (REQ-09).
  - Configuration : retrait d'un CI réservé au Manager (CFG-12), bloqué si un incident ou
    changement ouvert est lié au CI (CFG-13), liaison interdite vers ou depuis un CI Retiré
    (CFG-14).
  - Problèmes : modification d'une action (titre, description, échéance, RACI) réservée
    au R, à l'A ou à un Manager ; la mise à jour du seul statut reste ouverte à tous
    (PRB-24 — résout M7).

### Modifié

- **Passage à .NET 10 (LTS)** : API en `net10.0`, EF Core 10, Npgsql EF 10, JwtBearer 10,
  Swashbuckle 10 (OpenAPI 3), client LDAP 4 (asynchrone) ; images Docker `sdk:10.0` et
  `aspnet:10.0`. Frontend en **React 19**, Vite 8, Vitest 5. .NET 11 n'est encore qu'en
  version candidate : il sera adopté à sa sortie stable.

- **Recherche d'un compte dans l'annuaire** : les renvois (*referrals*) d'Active Directory sont
  ignorés ; un compte inconnu est refusé comme responsable d'un incident majeur, et la
  connexion ne journalise plus de faux échec LDAP.

- **Sous-titres des pages** : le numéro de version d'ITIL est retiré (« (ITIL) ») ; la page
  Problèmes citait une ancienne édition d'ITIL alors que l'application suit les pratiques
  actuelles.
- **Problèmes sur le socle commun** : le module Problèmes repose désormais, comme les autres
  pratiques, sur `Record` et `RecordController` (registre, transitions, transition forcée,
  périmètres, journal) ; il gagne un **gestionnaire du problème** (responsable AD, par défaut
  le gestionnaire qui qualifie, dans son « Mon travail », PRB-21). API inchangée pour les
  clients existants.
- **NIS-15** : créer une action d'amélioration depuis un écart est désormais réservé aux
  gestionnaires (du périmètre de l'évaluation), comme l'indique le tableau des droits ; l'API
  l'acceptait de tout utilisateur.
- **Validations du cycle de vie** (lot 1, étape 3) : prise en charge d'un incident avec un
  responsable (date de première prise en charge) ; code de résolution, un doublon relié à
  l'incident conservé ; motif de rejet des demandes et des changements ; plans exigés à
  l'évaluation d'un changement, fin planifiée ; propriétaire d'un CI ou d'un service en
  service ; nom de CI unique par environnement ; SLA en vigueur cohérent (cibles complètes et
  croissantes, un seul par service et client) ; amélioration mesurable à la validation,
  réalisée à l'étape 6, abandon motivé ; problèmes : valeurs fermées, contournement d'une
  erreur connue, cause racine et actions terminées pour résoudre, code de clôture, règles
  RACI à la modification d'une action, date d'achèvement conservée (#23, #24, #28).
- **Transitions de statut contraintes** (SOC-05) : chaque pratique n'accepte que les
  transitions de son cycle de vie documenté ; une autre est refusée avec les statuts
  accessibles, et la fiche ne propose plus que ceux-là. Statuts finaux : incident clos,
  demande rejetée ou close, changement rejeté ou clos, CI retiré, SLA expiré, amélioration
  réalisée.
- Page de connexion : titre « Piloter le service IT, de l'incident à l'amélioration. » ;
  sous-titre de marque « Plateforme ITIL ».

### Sécurité

- **Secrets d'exemple refusés** (S7) : hors développement, l'API refuse de démarrer avec la
  clé JWT, la clé du coffre de la découverte, le mot de passe du compte de service ou celui de
  la base livrés en exemple, ou avec une clé JWT de moins de 64 caractères ; le mode démonstration l'accepte explicitement
  (`Security:AllowSampleSecrets`) et le journalise.
- **Audience du jeton** (S8) : les jetons portent et doivent porter l'audience `S-Aloha`
  (`Jwt:Audience`).

### Corrigé

- **Annuaire injoignable** (R6) : la connexion répond « Annuaire injoignable » (503) au lieu
  de « identifiants invalides », et la recherche de personnes et de groupes répond 503 au lieu
  d'une erreur 500. Un contrôleur de domaine qui ne répond pas est abandonné après
  `Ldap:TimeoutSeconds` (5 s par défaut) au lieu du délai TCP du système (R7).

### Mise à jour

- **Secrets** : une installation hors démonstration qui garde la clé JWT, la clé du coffre
  (`Discovery:VaultKey`), le mot de passe de base ou celui du compte de service d'exemple ne
  démarre plus (S7) : les remplacer avant de
  mettre à jour. Les jetons émis avant la mise à jour n'ont pas d'audience : chacun se reconnecte
  une fois (S8).
- **.NET 10** : reconstruire les images (`docker compose build`) ; aucune migration de base
  n'accompagne ce passage. En développement : SDK .NET 10 et `dotnet-ef` 10
  (`dotnet tool update -g dotnet-ef --version 10.*`) ; `DOTNET_ROLL_FORWARD` n'est plus utile.
- `docker compose up` démarre désormais le service `embeddings` et télécharge le modèle
  `bge-m3` (environ 1,2 Go) au premier démarrage ; pour s'en passer :
  `docker compose up -d db api web` et `Embeddings__Url` vide
  ([exploitation § Recherche](docs/reference/exploitation.md#recherche)).
- **Découverte (CFG-45)** : définir `Discovery__VaultKey` (32 caractères au moins, hors du
  dépôt) **avant** d'enregistrer un premier identifiant, puis ne plus la changer : les
  secrets déjà chiffrés deviendraient illisibles. La migration `CmdbDiscovery` s'applique au
  démarrage. Le balayage IP a besoin que l'API joigne les réseaux visés (ping et ports TCP ;
  un conteneur sans ICMP s'en tient aux ports).
- **Portefeuille applicatif et actifs matériels (CFG-43, CFG-44)** : une application En
  service ou Hors service doit désormais porter son code, sa direction, son duo de
  gouvernance et sa criticité ; un équipement réseau, de stockage ou un poste, son
  constructeur, son numéro de série et son emplacement. Les CI existants restent lisibles,
  mais leur prochaine modification exigera ces champs : les compléter depuis l'inventaire
  (filtre « Gouvernance incomplète »).

## Étape du 2026-10-06 (ex-préversion 0.1.0)

Première ouverture publique du dépôt.

### Ajouté

- Console orientée action, composée côté serveur selon le rôle (Admin, Gestionnaire,
  Utilisateur).
- Gestion des problèmes : priorité impact × urgence, analyses de cause racine (5 Pourquoi,
  Ishikawa 6M, arbre des défaillances), erreurs connues, actions correctives avec matrice
  RACI affectée à des utilisateurs ou groupes AD.
- Sept pratiques ITIL en MVP : incidents, demandes, changements (avec calendrier),
  configuration (CI et relations), niveaux de service (catalogue et SLA), connaissances,
  amélioration continue ; liens entre enregistrements de tous les processus.
- Reporting : MTTR problèmes et incidents, taux de changements réussis, retards,
  volumétrie par processus.
- Identité Active Directory (LDAP → JWT), sans compte local ; thèmes clair et sombre.
- Mode démonstration : annuaire Samba AD et données d'exemple fictives, sans AD
  d'entreprise.
- Images publiées sur `ghcr.io` : `s-aloha-api`, `s-aloha-web`, `s-aloha-annuaire-demo`.
- Migrations EF, avec reprise des bases créées par les versions de développement.

### Mise à jour

- Première version : pas de mise à jour depuis une version publiée. Une base créée avant
  les migrations EF est reprise automatiquement
  ([ADR-0008](docs/decisions/adr-0008-migrations-ef.md)).
- Configuration par défaut destinée à l'évaluation : suivre la
  [liste de durcissement](docs/reference/securite.md#points-de-durcissement-avant-production)
  avant toute mise en production.
