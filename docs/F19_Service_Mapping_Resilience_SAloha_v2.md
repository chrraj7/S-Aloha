
# F19 – Service Mapping & Résilience

## Statut
Proposition de nouveau chantier pour S-Aloha.

---

# 1. Vision

Le chantier F19 a pour objectif d'apporter à S-Aloha une capacité de cartographie des services métier, de leurs dépendances applicatives, de leurs données et de leurs infrastructures.

Contrairement aux CMDB traditionnelles centrées sur l'inventaire technique, F19 adopte une approche orientée service permettant d'établir un lien direct entre les activités métier, les applications qui les supportent et les composants techniques qui les rendent opérationnelles.

L'objectif n'est pas de répondre uniquement à la question :

> « Qu'est-ce qui existe dans le système d'information ? »

mais également à des questions essentielles pour la continuité d'activité :

- Quel métier est impacté par un incident ?
- Quels services dépendent d'une application ?
- Quels composants doivent être restaurés en priorité ?
- Quel est l'impact d'une panne sur l'activité ?
- Dans quel ordre reconstruire un service ?

---

# 2. Valeur apportée à S-Aloha

F19 constitue le lien naturel entre plusieurs chantiers existants :

- BIA ;
- PRA ;
- PCA ;
- Gestion des risques ;
- Reconstruction ;
- Résilience opérationnelle.

La cartographie devient une représentation visuelle des dépendances identifiées dans les analyses d'impact métier et utilisées dans les scénarios de reprise.

---

# 3. Objectifs

## Objectifs fonctionnels

- Cartographier les services métier.
- Visualiser les dépendances applicatives et techniques.
- Identifier les composants critiques.
- Réaliser des analyses d'impact.
- Faciliter les exercices PRA et PCA.
- Préparer les scénarios de reconstruction.

## Objectifs stratégiques

- Renforcer la résilience du système d'information.
- Fournir une vision métier compréhensible par tous les acteurs.
- Réduire la dépendance aux connaissances individuelles.
- Accélérer les décisions lors d'incidents majeurs.

---

# 4. Principes directeurs

## Service First

Le point d'entrée principal est le service métier.

Exemple :

```text
Gestion des Sinistres
```

et non :

```text
VM-PROD-001
PostgreSQL-01
Firewall-02
```

Cette approche permet aux métiers, aux équipes PRA et aux équipes techniques de partager une même représentation du système d'information.

## Simplicité du modèle

La première version doit privilégier :

- un nombre limité d'objets ;
- un nombre limité de relations ;
- une visualisation immédiatement exploitable.

---

# 5. Modèle de référence

## Architecture à trois niveaux

```text
Tier 2 : Métier

Tier 1 : Applications & Données

Tier 0 : Infrastructure & Composants Techniques
```

## Tier 2 - Métier

Représente les processus ou capacités métier.

Exemples :

- Gestion des Sinistres
- Souscription
- Facturation
- Gestion des Contrats
- Relation Client

Attributs :

- Nom
- Criticité
- Responsable métier
- RTO
- RPO
- SLA

## Tier 1 - Applications & Données

Applications :

- Portail Sinistre
- API Sinistre
- CRM
- ERP
- GED

Données :

- Base Sinistre
- Base Client
- Datalake
- Stockage documentaire

## Tier 0 - Infrastructure & Composants Techniques

Infrastructure :

- Serveurs
- VM
- Clusters
- Kubernetes
- Stockage
- Cloud

Composants techniques :

- PostgreSQL
- Oracle
- RabbitMQ
- Kafka
- Redis
- Active Directory
- SMTP

---

# 6. Modèle de relations

| Relation | Description |
|-----------|-------------|
| SUPPORTED_BY | Le métier est supporté par une application |
| OWNS | Une application possède une donnée |
| READS | Une application consomme une donnée |
| WRITES | Une application produit une donnée |
| HOSTED_ON | Une application est hébergée sur une infrastructure |
| DEPENDS_ON | Une dépendance existe entre deux composants |

---

# 7. Cas d'usage métiers

## Analyse d'impact

Identifier automatiquement :

- les processus impactés ;
- les applications touchées ;
- les données concernées ;
- les dépendances critiques.

## Continuité d'activité

Visualiser rapidement les services critiques et leurs dépendances.

## PRA / PCA

Déterminer les prérequis techniques nécessaires à la reprise.

## Reconstruction

Définir et visualiser l'ordre logique de reconstruction.

---

# 8. Contribution à la reconstruction

Chaque composant pourra être enrichi avec :

- temps de reconstruction ;
- site de secours ;
- procédure associée ;
- automatisation disponible ;
- dernier test de restauration ;
- niveau de confiance.

Exemple :

```text
PostgreSQL PROD

Temps de reconstruction : 2h
Automatisation : Terraform
Dernier test réussi : 03/10/2026
```

L'objectif est de permettre à terme le calcul automatique du temps estimé de reconstruction d'un service métier.

---

# 9. User Stories

## US-01

En tant que responsable métier,
je souhaite visualiser les applications supportant mon activité,
afin de comprendre ses dépendances.

## US-02

En tant que responsable PRA,
je souhaite connaître les composants nécessaires à la reprise d'un service,
afin de préparer les plans de continuité.

## US-03

En tant qu'équipe technique,
je souhaite visualiser les dépendances applicatives,
afin d'évaluer l'impact d'un changement.

## US-04

En tant que responsable reconstruction,
je souhaite identifier les composants bloquants,
afin de réduire le temps de retour à la normale.

---

# 10. Interfaces utilisateur

## Catalogue des services

Point d'entrée principal orienté métier.

## Fiche service

Vue détaillée :

- criticité ;
- RTO ;
- RPO ;
- propriétaires ;
- applications ;
- dépendances.

## Cartographie interactive

```text
Tier 2
[Gestion des Sinistres]

Tier 1
[Portail]
[API]
[Base Sinistre]

Tier 0
[PostgreSQL]
[Kubernetes]
[Active Directory]
```

Fonctionnalités :

- zoom ;
- navigation ;
- recherche ;
- filtrage ;
- analyse d'impact.

---

# 11. Architecture technique cible

## Frontend

- React
- TypeScript
- Vite
- Tailwind CSS
- Shadcn/UI

## Moteur de cartographie

- React Flow (@xyflow/react)

---

# 12. Roadmap

## V1 - Cartographie fondamentale

- modèle de données ;
- catalogue des services ;
- gestion des dépendances ;
- visualisation graphique.

## V2 - Analyse d'impact

- propagation des impacts ;
- recherche de chemins ;
- indicateurs de criticité.

## V3 - Résilience et reconstruction

- gestion des temps de reconstruction ;
- scénarios de reprise ;
- calcul de dépendances critiques ;
- simulation de reconstruction.

---

# 13. Bénéfices attendus

## Pour les métiers

- meilleure compréhension du SI ;
- visibilité des services critiques ;
- meilleure communication avec l'IT.

## Pour les équipes techniques

- maîtrise des dépendances ;
- analyse d'impact facilitée ;
- meilleure préparation des changements.

## Pour les équipes PRA/PCA et Reconstruction

- préparation des plans de reprise ;
- aide à la reconstruction ;
- visualisation des chemins critiques.

## Pour S-Aloha

F19 transforme la CMDB en un véritable outil de résilience orienté :

```text
Activités
↓
Services
↓
Applications
↓
Données
↓
Infrastructure
```

et renforce la cohérence globale des chantiers de continuité d'activité déjà présents dans S-Aloha.
