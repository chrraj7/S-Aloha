# ADR-0031 — Cartographie de la CMDB et résilience : une carte en couches, des données de reconstruction, React Flow

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-09
- **Statut** : proposé
- **Décideur** : Leipa

## Contexte

La CMDB de S-Aloha porte déjà ce qu'il faut pour raisonner sur une panne : un modèle à trois
couches, des relations orientées, une vue d'impact transitive, les services supportés par chaque
CI, le RTO et le RPO des applications
([gestion de la configuration](../reference/practices/service-configuration-management.md), CFG-04 à
CFG-06, CFG-21, CFG-43). Mais elle se lit comme un **inventaire** : des registres et des fiches,
une liste en retrait pour l'impact d'un CI. Personne ne voit d'un coup ce dont un service
dépend, et un service n'est dit dégradé que si un CI relié **directement** tombe (CFG-18).

Or la résilience demande justement cette vue d'ensemble. NIS 2 attend une cartographie des
systèmes d'information, une continuité et une reprise d'activité, et des exercices (thématiques
du référentiel, [conformité NIS 2](../reference/practices/nis2-compliance.md)). Après une
cyberattaque, la question est de savoir dans quel ordre reconstruire, et en combien de temps.

Le mainteneur a proposé le chantier le 2026-12-09 : une cartographie associée à la CMDB, utile à
la résilience de l'organisation et qui prépare dès maintenant la reconstruction.

## Décision

1. **Une carte en trois tiers de la CMDB**, à trois portées : un service, un CI, la CMDB filtrée
   ([CAR-05 à CAR-07](../reference/mapping-and-resilience.md#31-modèle-et-carte)). Les tiers
   sont ceux de la proposition, gardés tels quels (décision du mainteneur du 2026-12-09) :
   Tier 2 — Métier, Tier 1 — Applications et données, Tier 0 — Infrastructure et composants
   techniques. Le tier se déduit du type du CI ; il ne se saisit pas. Le modèle à trois couches
   de la CMDB (CFG § 3.1) ne change pas.
2. **La couche métier est le catalogue des services** existant. Il gagne un RTO et un RPO cibles
   (CAR-04). Il n'y a pas de nouvel objet « processus métier » : un seul objet métier évite de
   doubler le catalogue et ses SLA.
3. **Les données deviennent des CI** : un type « Données » (le jeu de données, distinct du moteur
   « Base de données ») et trois relations, *Possède*, *Lit* et *Écrit*. La perte des données
   touche l'application qui s'en sert (CAR-02, CAR-03).
4. **La reconstruction se prépare dès le modèle.** Chaque CI peut porter une fiche de
   reconstruction : durée, site de secours, procédure (un article de connaissance),
   automatisation, confiance, tests de restauration. De ces fiches et des relations se calculent
   l'ordre de reconstruction en vagues et la durée estimée d'un service, par le chemin critique
   (CAR-15 à CAR-18).
5. **Tout se calcule, rien ne se devine.** Le chantier n'emploie pas de modèle de langage :
   couches, chemins, vagues, durées et incohérences se calculent à partir de la CMDB. Ils se
   testent donc en CI, et la preuve NIS 2 est calculée comme celle de la découverte (CAR-19,
   [NIS-25](../reference/practices/nis2-compliance.md#5-règles-de-gestion)).
6. **Le dessin passe par React Flow** (`@xyflow/react`, licence MIT ; ses dépendances
   `@xyflow/system`, `zustand`, `classcat` et `d3-*` sont sous licence MIT, ISC ou BSD-3-Clause, pour
   `d3-ease`, compatibles avec l'[AGPLv3](adr-0006-agplv3-licence.md)). C'est le choix du mainteneur, pour le zoom, le
   déplacement, la mini-carte et l'interaction prêts à l'emploi. Trois conditions s'y
   attachent :
   - les pages de cartographie se chargent à part, et le reste de l'interface ne charge pas la
     bibliothèque ;
   - les couleurs viennent des jetons du thème, clair et sombre
     ([ADR-0005](adr-0005-token-based-visual-language-in-native-css.md)) ;
   - chaque carte a une vue en tableau, pour le clavier et les lecteurs d'écran (CAR-10,
     CAR-11).

## Conséquences

- L'interface passe de trois à quatre dépendances d'exécution directes ; le contrôle
  « Dépendances ajoutées » de la CI le signale à la PR de l'interface, qui renvoie à cette
  décision. La bibliothèque et sa feuille de style forment un morceau à part (environ 86 Ko
  compressés à l'étape 2), chargé au premier affichage d'une carte.
- Le type de CI et les types de relation s'enrichissent (migration) ; CFG-02, CFG-05 et CFG-18
  sont amendées, et le catalogue des services gagne deux champs.
- Une carte se calcule à la demande, bornée à 500 nœuds ; une carte globale du SI non filtrée
  n'est pas dessinée.
- La carte suit les périmètres comme le reste : un CI d'un autre périmètre apparaît sans être
  décrit, mais compte dans les calculs (CAR-08).
- **La redondance n'est pas modélisée** : toute dépendance est nécessaire, donc un composant
  doublé compte comme indispensable. L'estimation reste prudente. Une règle « *k* membres sur
  *n* » est une suite possible, à décider avec un besoin réel.
- Un cycle de dépendances empêche l'ordre de reconstruction : il est signalé, jamais réparé
  d'office.
- L'analyse d'impact métier (impacts dans le temps, par service) et les exercices de reprise ne
  font pas partie de ce chantier. Ils pourront former une pratique à part, la gestion de la
  continuité des services, qui s'appuiera sur cette carte.

## Alternatives envisagées

- **Un dessin en SVG natif, sans dépendance** : couches fixes, zoom par `viewBox`, alternative
  en tableau. Écarté par le mainteneur : il faudrait réécrire le zoom, le déplacement, la
  mini-carte et la sélection que React Flow apporte, pour un gain de poids qui disparaît avec un
  chargement à part.
- **Quatre bandes** (services, applications et données, infrastructure technique, matériel),
  spécifiées d'abord : écartées par le mainteneur le même jour, qui garde les trois tiers de la
  proposition.
- **La pile proposée avec React Flow** (TypeScript, Tailwind, Shadcn/UI) : écartée par les
  ADR-0004 et ADR-0005. L'interface reste en JavaScript, avec son CSS à jetons.
- **Un objet « processus métier » au-dessus des services** : écarté, car il doublerait le
  catalogue des services, sa criticité, ses propriétaires et ses SLA.
- **Les données comme attributs d'une application** : écarté, car une même base sert souvent
  plusieurs applications, et sa perte doit se propager à chacune.
- **Une analyse d'impact métier dès ce chantier** : reportée, comme une pratique à part. Ce
  chantier en pose la carte et les données de continuité.
