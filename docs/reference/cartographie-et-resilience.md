# 🕸️ Cartographie de la CMDB et résilience

> <!-- site:hors -->Chantier F19, fait : les 21 règles le 2026-12-09, les captures le même jour, la mise en avant le 2026-12-10. <!-- /site:hors -->La CMDB se lit aujourd'hui comme un inventaire : des registres et des
> fiches. La cartographie la **dessine** en trois tiers : le métier (les services) en haut, puis
> les applications et leurs données, puis l'infrastructure et les composants techniques. Elle sert la **résilience** de
> l'organisation : savoir ce qu'une panne touche, ce qui est critique et dans quel ordre
> reconstruire un service, avec des preuves pour NIS 2. Tous les calculs sont déterministes,
> sans modèle de langage. Préfixe des règles : **CAR**. Décision :
> [ADR-0031](../decisions/adr-0031-cartographie-et-resilience.md).

<sub>[← Gestion de la configuration](processus/gestion-de-la-configuration.md) · [Gestion des niveaux de service](processus/gestion-des-niveaux-de-service.md) · [Conformité NIS 2](processus/conformite-nis2.md) · [Continuité des services](processus/gestion-de-la-continuite-des-services.md)</sub>

## 1. Objectif

Après un incident majeur ou une cyberattaque, trois questions comptent : quel service est
touché, de quoi dépend-il, dans quel ordre le reconstruire. La CMDB contient déjà une partie des
réponses, mais on ne les voit qu'une fiche à la fois. La cartographie les montre d'un coup et
y ajoute ce qui manque pour la reprise : les données comme objets, les cibles de continuité des
services et une fiche de reconstruction par composant.

Ce qui existe déjà, et qu'elle ne refait pas :

| Existant | Règle |
|---|---|
| Modèle à trois couches : applications, infrastructure technique, matériel | [CFG § 3.1](processus/gestion-de-la-configuration.md#31-modèle-à-trois-couches) |
| Relations orientées entre CI : *Dépend de*, *Héberge*, *Fait partie de*, *Se connecte à* | [CFG-02, CFG-03](processus/gestion-de-la-configuration.md#5-règles-de-gestion) |
| Vue d'impact transitive, en amont et en aval, sens de propagation d'une panne | [CFG-04 à CFG-06](processus/gestion-de-la-configuration.md#5-règles-de-gestion) |
| Services supportés par un CI, services touchés, impact d'un changement, notifications | [CFG-20 à CFG-22](processus/gestion-de-la-configuration.md#6-délais-calculs-et-alertes) |
| Portefeuille applicatif : criticité, RTO et RPO, propriétaires métier et technique | [CFG-43](processus/gestion-de-la-configuration.md#5-règles-de-gestion) |
| Catalogue des services : criticité, propriétaire, heures de service, SLA | [SLM-01](processus/gestion-des-niveaux-de-service.md) |
| Relations proposées par la découverte, puis par la CMDB assistée | [CFG-55, CFG-56](processus/gestion-de-la-configuration.md#5-règles-de-gestion), [CMDB assistée](cmdb-assistee.md) |
| Preuve calculée de la découverte pour NIS 2 | [NIS-25](processus/conformite-nis2.md#5-règles-de-gestion) |

## 2. Modèle

Trois tiers, de haut en bas, ceux de la proposition du chantier (décision du mainteneur du
2026-12-09). Les flèches suivent le sens des relations (source → cible) ; la propagation d'une
panne suit CFG-05, complétée par CAR-03.

```mermaid
flowchart TD
    subgraph T2 ["Tier 2 — Métier"]
        SVC["Service du catalogue<br/>criticité, RTO et RPO cibles"]
    end
    subgraph T1 ["Tier 1 — Applications et données"]
        APP["Application<br/>criticité, RTO, RPO"]
        DATA["Données<br/>RTO, RPO, RGPD"]
    end
    subgraph T0 ["Tier 0 — Infrastructure et composants techniques"]
        SRV["Serveurs, VM, conteneurs"]
        DB["Bases de données, logiciels"]
        HW["Réseau, stockage, postes"]
    end

    APP -->|"Supporte"| SVC
    APP -->|"Possède, Lit, Écrit"| DATA
    SRV -->|"Héberge"| APP
    DATA -->|"Dépend de"| DB
    SRV -->|"Se connecte à"| HW
```

Les tiers ne remplacent pas le modèle à trois couches de la CMDB
([CFG § 3.1](processus/gestion-de-la-configuration.md#31-modèle-à-trois-couches)), qui reste
tel quel : le Tier 1 en reprend la couche des applications, le Tier 0 réunit ses couches
« Infrastructure technique » et « Matériel ».

Chaque CI de la carte d'un service peut porter une **fiche de reconstruction** (CAR-15) : durée,
site de secours, procédure, automatisation, confiance, tests de restauration. De ces fiches et
des relations se calculent l'ordre de reconstruction (CAR-16) et la durée estimée d'un service
(CAR-18). Toute dépendance est **nécessaire** : la redondance (un groupe qui tient tant que *k*
de ses *n* membres tiennent) n'est pas modélisée dans ce chantier (ADR-0031). Éprouver ces données par des exercices, conduire une reconstruction
en direct et piloter la capacité de reconstruction (niveau par service, indice) relèvent de la [gestion de la continuité des services](processus/gestion-de-la-continuite-des-services.md).

La carte du service Messagerie des données de démonstration, la panne de sa baie de stockage simulée, avec les écarts de
continuité au-dessus ; son plan de reconstruction ; les composants critiques.

![Carte d'un service en trois tiers, panne simulée](../screenshots/31-cartographie-service.png)

![Plan de reconstruction d'un service, en vagues, avec la durée estimée](../screenshots/32-plan-de-reconstruction.png)

![Reconstruction › Ordre de reconstruction : composants critiques](../screenshots/33-resilience.png)

## 3. Règles

### 3.1. Modèle et carte

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CAR-01 | **Tiers** : la carte range ses nœuds en trois tiers, de haut en bas : **Tier 2 — Métier** (les services du catalogue, SLM-01) ; **Tier 1 — Applications et données** (types Application et Données) ; **Tier 0 — Infrastructure et composants techniques** (tous les autres types : Serveur, Base de données, Réseau, Stockage, Poste de travail, Logiciel, Autre). Le tier se déduit du type ; il ne se saisit pas | ✅ (2026-12-09 : chaque nœud des cartes porte son tier, `tier` 2, 1 ou 0) | 3 |
| CAR-02 | **Type « Données »** : un jeu de données (base client, entrepôt de données, stockage documentaire), distinct du type « Base de données », qui désigne le moteur. Comme une application, il porte un RTO, un RPO (heures, positifs) et la sensibilité RGPD ([CFG § 3.3](processus/gestion-de-la-configuration.md#33-portefeuille-applicatif-citype--application)) ; propriétaire obligatoire En service ([CFG-11](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) | ✅ (2026-12-09) | 3 |
| CAR-03 | **Relations des données** : *Possède*, *Lit* et *Écrit*, d'un CI Application vers un CI Données (400 pour un autre type de source ou de cible) ; un CI Données a au plus une application propriétaire (*Possède* ; 409 au second) ; CFG-03 s'applique. Propagation ([CFG-05](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) : la perte des données touche l'application qui les possède, les lit ou les écrit | ✅ (2026-12-09 ; aussi pour les relations proposées par la CMDB assistée) | 3 |
| CAR-04 | **Continuité d'un service** : un service porte un **RTO cible** et un **RPO cible** (heures, positifs, facultatifs), tenus par les gestionnaires comme le reste du catalogue ([SLM-01](processus/gestion-des-niveaux-de-service.md)) ; la fiche du service les affiche avec l'état de cohérence (CAR-13) | ✅ (2026-12-09 ; l'état de cohérence vient avec CAR-13, étape 3) | 3 |
| CAR-05 | **Carte d'un service** : le service, les CI qui le supportent ([CFG-21](processus/gestion-de-la-configuration.md#6-délais-calculs-et-alertes)), puis, de proche en proche, tout ce dont ils dépendent au sens de CFG-05 (l'amont de CFG-04) ; chaque CI une fois ([CFG-06](processus/gestion-de-la-configuration.md#5-règles-de-gestion)), avec les relations entre ces nœuds ; CI retirés exclus. Au plus 500 nœuds : au-delà, la carte est tronquée et le dit, avec le nombre de nœuds omis | ✅ (2026-12-09 : `GET /api/services/{id}/map`, onglet « Cartographie » du service) | 3 |
| CAR-06 | **Carte d'un CI** : centrée sur le CI, son amont et son aval (CFG-04) jusqu'à une profondeur choisie (1 à 5, 2 par défaut), et les services touchés (CFG-21) ; même borne que CAR-05 | ✅ (2026-12-09 : `GET /api/configuration-items/{id}/map`, « Voir sur la carte ») | 3 |
| CAR-07 | **Carte de la CMDB** : les CI non retirés des périmètres de l'utilisateur et leurs relations, filtrés par périmètre, environnement, tier, type, criticité ou service. Au-delà de 500 nœuds, la page demande un filtre au lieu de dessiner | ✅ (2026-12-09 : `GET /api/configuration-items/map`, Configuration › Cartographie) | 3 |
| CAR-08 | **Périmètres** : un nœud d'un périmètre que l'utilisateur ne voit pas figure comme « CI d'un autre périmètre », sans référence, titre ni lien ([PER-08](perimetres.md)) ; la carte se poursuit au-delà de lui, et il compte dans les calculs (CAR-09, CAR-13, CAR-14, CAR-16, CAR-18). Les services, référentiel partagé, sont visibles de tous ([PER-05](perimetres.md)) | ✅ (2026-12-09) | 3 |
| CAR-09 | **Service dégradé, de proche en proche** : [CFG-18](processus/gestion-de-la-configuration.md#5-règles-de-gestion) s'étend à la carte du service. Un service En service est dégradé dès qu'un CI de sa carte (CAR-05) est Hors service, et non plus seulement un CI qui lui est relié directement ; la fiche du service nomme le CI et le chemin qui le relie au service | ✅ (2026-12-09) | 3 |
| CAR-10 | **Dessin** : par React Flow (`@xyflow/react`, [ADR-0031](../decisions/adr-0031-cartographie-et-resilience.md)), sur des pages chargées à part (le reste de l'interface ne charge pas la bibliothèque). Les trois tiers de CAR-01, en bandes horizontales ; un nœud montre le type, la référence, le titre, le statut et la criticité ; une arête montre la relation, avec une flèche dans le sens de la propagation d'une panne. Positions calculées par couche ; déplacer un nœud ne s'enregistre pas. Zoom, déplacement, mini-carte, recherche d'un nœud, filtres. Un clic, ou Entrée, ouvre un panneau de détail à côté de la carte : statut, criticité, écarts de continuité (CAR-13), voisins en amont et en aval, accès à la fiche ; un double clic ouvre la fiche. La relation d'une arête s'écrit au survol, au focus, sur une chaîne mise en avant, ou sur toutes à la demande ; un flux réseau ou de données est en pointillé. Réglages d'affichage : orientation verticale ou horizontale, famille de relations, éléments isolés masqués, tier ou hôte replié, plein écran. **Ils ne changent que le dessin** : recherche, simulation (CAR-12), chaîne d'un élément, chemin entre deux éléments, tableau et export CSV portent sur la carte entière, et une analyse dit combien de ses éléments ne sont pas dessinés. L'export SVG, lui, reprend la carte telle qu'elle est réglée, y compris ce qui est hors de l'écran. Couleurs tirées des jetons du thème, clair et sombre ([ADR-0005](../decisions/adr-0005-langage-visuel-a-jetons-en-css-natif.md)) | ✅ (2026-12-09 ; dans un tier, ce dont un nœud du même tier dépend se place sur une ligne en dessous de lui ; une arête qui saute une ligne passe en équerre à droite de la colonne ; panneau de détail, réglages d'affichage et export SVG : 2027-01-01) | 3 |
| CAR-11 | **Vue en tableau** : chaque carte a sa vue en tableau, au même contenu (tier, CI, relation, CI relié, distance), lisible au clavier et au lecteur d'écran, exportable en CSV | ✅ (2026-12-09) | 3 |

### 3.2. Résilience

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CAR-12 | **Simulation « si ce composant tombe »** : choisir un ou plusieurs nœuds surligne ce qu'ils touchent (l'aval de CFG-04), avec la distance à la panne la plus proche, et les services touchés, sans rien modifier ni notifier. Plusieurs pannes donnent la réunion de ce que chacune touche : la redondance n'étant pas modélisée ([ADR-0031](../decisions/adr-0031-cartographie-et-resilience.md)), un seul membre d'un groupe en panne touche déjà le service. Le résultat ne dépend pas des réglages d'affichage (CAR-10) | ✅ (2026-12-09 : sur la carte chargée ; le choix se fait aussi au clavier, par une liste ; plusieurs pannes et distance : 2027-01-01) | 3 |
| CAR-13 | **Cohérence de la continuité**, signalée sur la carte et la fiche du service, sans blocage : une application ou des données de sa carte dont le RTO dépasse le RTO cible du service ; des données dont le RPO dépasse son RPO cible ; une application ou des données sans RTO, dans la carte d'un service qui a un RTO cible ; une durée estimée de reconstruction (CAR-18) supérieure au RTO cible | ✅ (2026-12-09 : dans la carte du service et Configuration › Résilience ; `GET /api/services/continuity`) | 3 |
| CAR-14 | **Composants critiques** : un CI est critique s'il touche (l'aval de CFG-04) au moins un service de criticité Élevée ou une application Vitale. La liste les classe par nombre de services touchés, criticité la plus haute et RTO cible le plus court, et dit si leur fiche de reconstruction est complète (CAR-15). La carte les met en évidence à la demande, d'après la même liste. Dans les périmètres de l'utilisateur | ✅ (2026-12-09 ; sur la carte : 2027-01-01 ; les appuis de tous les services lus en une fois, #960) | 3 |

### 3.3. Reconstruction

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CAR-15 | **Fiche de reconstruction** d'un CI (onglet « Reconstruction ») : durée de reconstruction (heures, une décimale, positive), site de secours (texte 150), procédure (lien vers un article de connaissance, [KB](processus/gestion-des-connaissances.md)), automatisation (Aucune, Partielle, Complète) et son outil (texte 100), niveau de confiance (Faible, Moyen, Élevé). Modifiable par qui modifie le CI ; **complète** quand la durée, la procédure et un test de restauration réussi depuis moins de 12 mois (CAR-17) sont là | ✅ (2026-12-09 ; la procédure se désigne par la référence de l'article ; une procédure d'un autre périmètre déjà retenue est gardée ; durée mesurée lors d'une épreuve affichée « à revoir », retenue ou écartée : ✅ [SCM-17](processus/gestion-de-la-continuite-des-services.md#52-conduite-en-direct), 2026-12-21) | 3 |
| CAR-16 | **Ordre de reconstruction** d'un service : les CI de sa carte (CAR-05) rangés en **vagues**. Un CI vient après tout ce dont il dépend (CFG-05) ; la vague 1 n'a pas de prérequis. Un cycle de dépendances est signalé, avec les CI en cause, et l'ordre n'est pas donné. Imprimable et exportable en CSV (vague, CI, durée, procédure, site de secours) | ✅ (2026-12-09 ; onglet « Reconstruction » du service ; plan d'exécution de plusieurs services à la fois, les CI d'un cycle regroupés dans une vague : ✅ [SCM-12](processus/gestion-de-la-continuite-des-services.md#52-conduite-en-direct), 2026-12-21) | 3 |
| CAR-17 | **Tests de restauration** : le propriétaire du CI ou un Manager enregistre un test (date, résultat Réussi ou Échoué, commentaire), comme une vérification ([CFG-15](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) ; le dernier test s'affiche sur la fiche de reconstruction. Un CI de la carte d'un service, sans test réussi depuis **12 mois**, remonte en relance à son propriétaire (Mon travail) et aux gestionnaires du périmètre (Relances) | ✅ (2026-12-09 ; relances : Mon travail, Relances, Configuration › Résilience ; `GET /api/configuration-items/restoration-due` ; une épreuve, exercice mesuré ou activation réelle, enregistre aussi ces tests : ✅ [SCM-06](processus/gestion-de-la-continuite-des-services.md#51-exercices-et-activations-réelles), 2026-12-21 ; les appuis et les CI retirés lus une fois pour tous les services, #960) | 3 |
| CAR-18 | **Durée estimée de reconstruction** d'un service : la plus longue chaîne de durées de l'ordre de reconstruction (CAR-16), les CI d'une même vague étant reconstruits en parallèle (chemin critique) ; la carte montre ce chemin. Un CI sans durée rend l'estimation **incomplète** : la fiche nomme ceux qui manquent, jamais une durée nulle | ✅ (2026-12-09) | 3 |

### 3.4. NIS 2 et pilotage

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CAR-19 | **Preuve calculée de la résilience** (comme [NIS-25](processus/conformite-nis2.md#5-règles-de-gestion)) : sur une exigence des thématiques « Cartographie des systèmes d'information », « Continuité et reprise d'activité » ou « Exercices, tests et entraînements », « Joindre l'état de la résilience » ajoute à la réponse une preuve **figée à sa date**, calculée dans le périmètre de l'évaluation : services En service cartographiés (au moins un CI) ; services avec RTO et RPO cibles, et ceux dont la durée estimée tient le RTO ; composants critiques à fiche de reconstruction complète ; tests de restauration de moins de 12 mois, échoués, jamais faits ; incohérences (CAR-13). Une par réponse, à côté de celle de la découverte ; tant que l'évaluation n'est pas validée ; exigence d'une autre thématique : 400 | ✅ (2026-12-09 : type de preuve `resilience` ; services du périmètre de l'évaluation ou supportés par l'un de ses CI ; enrichie le 2026-12-21 de l'indice, des niveaux, des exercices réalisés, des épreuves, du taux de préparation et de l'âge du dossier hors ligne : [SCM-24](processus/gestion-de-la-continuite-des-services.md#6-délais-calculs-et-alertes) ; carte, plan et écarts de tous les services calculés sur une seule lecture de la CMDB, le nombre de requêtes ne croît plus avec celui des services : `ResilienceEvidenceTests.CAR_19_l_etat_de_la_resilience_lit_la_CMDB_une_fois_pour_tous_les_services`, #1014) | 3 |
| CAR-20 | **Indicateurs** (reporting de la configuration, gestionnaires, périmètres gérés) : part des services En service cartographiés, part avec RTO et RPO cibles, composants critiques à fiche complète, tests de restauration à jour, services dont la durée estimée dépasse le RTO cible | ✅ (2026-12-09 : section « Résilience » de l'onglet Configuration et inventaire, et son export) | 3 |
| CAR-21 | **Serveur MCP** : un outil `service_map`, en lecture seule, donne la carte d'un service ou d'un CI et l'ordre de reconstruction d'un service, dans les périmètres du jeton ([serveur MCP](serveur-mcp.md)) | ✅ (2026-12-09 ; « Mon travail » du serveur MCP porte aussi les tests de restauration à refaire) | 3 |

## 4. Interface

| Endroit | Contenu | Statut |
|---|---|---|
| Cartographie › Cartographie (`/configuration/map`) | Carte de la CMDB en trois tiers (CAR-07) et ses filtres ; carte d'un CI (`?ci=`, CAR-06) ; recherche d'un élément, panneau de détail, réglages d'affichage, export SVG (CAR-10) ; simulation d'une ou plusieurs pannes (CAR-12), chaîne d'un élément, chemin entre deux éléments, composants critiques (CAR-14) ; bascule carte et tableau, export CSV (CAR-11) | ✅ |
| Reconstruction › Ordre de reconstruction (`/configuration/resilience`) | Page titrée comme son entrée de menu (#948) ; premier onglet, « Ordre de reconstruction » : les services En service à remonter en premier, criticité la plus haute puis RTO cible le plus court, avec leur durée estimée face au RTO, et les vagues du service choisi (`?service=`), durée, chemin critique et export CSV (CAR-16, CAR-18) ; puis composants critiques (`?tab=critical`, CAR-14), tests de restauration à refaire (CAR-17), continuité des services : durée estimée et écarts (CAR-13, CAR-18) | ✅ |
| Fiche d'un service | RTO et RPO cibles, dégradation et chemin (CAR-04, CAR-09) ; onglet « Cartographie » : carte, écarts de continuité (CAR-13), simulation d'une panne (CAR-12) ; onglet « Reconstruction » : vagues, durée estimée et chemin critique, export CSV, impression (CAR-16, CAR-18) | ✅ |
| Fiche d'un CI | « Voir sur la carte » dans l'onglet « Relations et impact » (CAR-06) ; onglet « Reconstruction » : fiche et tests (CAR-15, CAR-17) ; type Données et ses relations (CAR-02, CAR-03) | ✅ |
| Reporting › Configuration et inventaire | Section « Résilience » (gestionnaires) : services cartographiés, avec RTO et RPO cibles, dont la reconstruction dépasse le RTO ; composants critiques à fiche complète ; tests de restauration à jour (CAR-20) | ✅ |
| Console | Tests de restauration à refaire : Mon travail (propriétaire), Relances (gestionnaires) (CAR-17) | ✅ |
| Évaluation NIS 2 | « Joindre l'état de la résilience » sur les exigences visées (CAR-19) | ✅ |

## 5. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/services/{id}/map` | User, service visible | Carte d'un service (CAR-05, CAR-08), cohérence (CAR-13) |
| `GET /api/configuration-items/{id}/map?depth=` | User, CI visible | Carte d'un CI (CAR-06) |
| `GET /api/configuration-items/map?perimeter=&environment=&tier=&type=&criticality=&service=` | User | Carte de la CMDB (CAR-07) ; au-delà de 500 nœuds, le nombre seul |
| `GET /api/services/{id}/reconstruction` | User, service visible | Vagues, durée estimée, chemin critique, CI sans durée, cycle éventuel (CAR-16, CAR-18) ; `?format=csv` |
| `GET`, `PUT /api/configuration-items/{id}/reconstruction` | User ; écriture : droit de modifier le CI | Fiche de reconstruction (CAR-15) |
| `POST /api/configuration-items/{id}/restoration-tests` | Propriétaire du CI ou Manager | Test de restauration (CAR-17) |
| `GET /api/configuration-items/critical` | User | Composants critiques (CAR-14) |
| `GET /api/configuration-items/restoration-due` | User | CI de mes périmètres sur la carte d'un service En service, sans test de restauration réussi depuis 12 mois (CAR-17) |
| `GET /api/services/continuity` | User | Services En service : RTO et RPO cibles, durée estimée, écarts de continuité, ceux qui en ont d'abord (CAR-13, CAR-18) |
| `POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence` | User | Preuve calculée de la résilience (CAR-19) ; 400 hors des thématiques visées ou si l'évaluation est validée |

## 6. Scénarios d'acceptation

- **CAR-03** — *Étant donné* une application « Portail Sinistre » qui *lit* les données « Base Sinistre », *quand* « Base Sinistre » passe Hors service, *alors* la vue d'impact de « Base Sinistre » cite « Portail Sinistre » en aval ; *quand* une seconde application déclare *posséder* « Base Sinistre », *alors* 409.
- **CAR-05** — *Étant donné* le service « Gestion des sinistres » supporté par « Portail Sinistre », hébergé sur une VM elle-même hébergée sur un serveur physique, *quand* on ouvre sa carte, *alors* le service figure au Tier 2, l'application au Tier 1, la VM et le serveur physique au Tier 0.
- **CAR-08** — *Étant donné* une VM du périmètre Usine sous une application du Siège, *quand* un utilisateur du seul Siège ouvre la carte du service, *alors* la VM figure comme « CI d'un autre périmètre », sans nom ni lien, et le serveur physique du Siège qui l'héberge figure en dessous.
- **CAR-09** — *Étant donné* un service relié à une application qui dépend d'une base Hors service, *quand* on ouvre la fiche du service, *alors* il est signalé dégradé, avec la base et le chemin application → base.
- **CAR-13** — *Étant donné* un service au RTO cible de 4 heures, dont une application a un RTO de 8 heures, *quand* on ouvre sa fiche, *alors* l'incohérence est signalée et rien n'est bloqué.
- **CAR-16** — *Étant donné* un serveur physique (2 h), une VM (1 h) qu'il héberge et une application (3 h) que la VM héberge, *quand* on demande l'ordre de reconstruction du service, *alors* trois vagues dans cet ordre et une durée estimée de 6 heures (CAR-18) ; *quand* une relation crée un cycle, *alors* le cycle est signalé et aucun ordre n'est donné.
- **CAR-18** — *Étant donné* la même carte sans durée pour la VM, *quand* on ouvre l'onglet Reconstruction, *alors* l'estimation est dite incomplète et nomme la VM.
- **CAR-17** — *Étant donné* un CI de la carte d'un service dont le dernier test réussi date de 13 mois, *quand* son propriétaire ouvre la console, *alors* le CI figure dans Mon travail parmi les tests de restauration à refaire.
- **CAR-19** — *Étant donné* une évaluation En cours du périmètre Siège et l'exigence `13.1-EI/EE`, *quand* un User joint l'état de la résilience, *alors* une preuve datée du jour donne les services cartographiés et les tests de restauration du seul Siège ; sur l'exigence `10.A.1-EI/EE`, 400.
