# ADR-0032 — Gestion de la continuité des services : des exercices mesurés, une capacité de reconstruction suivie dans le temps

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-18
- **Statut** : proposé
- **Décideur** : Leipa

## Contexte

La cartographie de la CMDB et résilience (F19,
[ADR-0031](adr-0031-cartographie-et-resilience.md)) prépare la reconstruction **sur le papier** :
RTO et RPO cibles des services, fiche de reconstruction par CI, ordre en vagues, durée estimée par
le chemin critique, tests de restauration CI par CI. Elle laissait hors du chantier les
exercices de reprise, « une pratique à part, la gestion de la continuité des services, pourra
suivre ».

Le 2026-12-09, le mainteneur a décidé deux compléments, à spécifier le moment venu : le **suivi
des exercices** de reprise et de crise (programme, résultats ; thématique NIS 2 « Exercices, tests
et entraînements ») et le **pilotage de la capacité de reconstruction** (vue d'ensemble et
évolution dans le temps). La proposition (#735) posait six décisions. Le mainteneur les a
tranchées le 2026-12-18 : les options recommandées pour les quatre premières, l'autre option pour
la preuve NIS 2 et pour le calendrier du pilotage.

Le référentiel NIS 2 embarqué consacre son objectif 15 aux exercices (15.1-EI/EE, 15.2-EE,
15.3-EE), et ses objectifs 13 (continuité) et 14 (gestion de crise) en dépendent. Rien, dans
S-Aloha, ne dit aujourd'hui si un service a vraiment repris dans son RTO cible.

## Décision

1. **Une pratique à part**, la gestion de la continuité des services (préfixe `SCM`), au gabarit
   des pratiques ([gestion de la continuité des services](../reference/processus/gestion-de-la-continuite-des-services.md)).
   Son objet est l'**exercice** (`EXE-AAAA-NNNN`), de type Reprise ou Crise, au format Sur table,
   Simulation ou Grandeur réelle. Son cycle est Planifié, Préparé, Réalisé, Clos, et Annulé avec
   un motif (décision D1).
2. **Une Reprise se mesure** : pour chaque service visé, un RTO mesuré et un RPO constaté,
   comparés au RTO et au RPO cibles et à la durée estimée. Un dépassement est signalé, jamais
   bloquant ; une durée mesurée au-delà de l'estimation signale une estimation à revoir (SCM-20).
3. **L'exercice écrit les tests de restauration** : la réalisation d'une Reprise enregistre le test
   de chaque CI exercé (CAR-17), réussi ou échoué. Un seul geste, et la fiche de reconstruction se
   complète d'elle-même (SCM-06, décision D2).
4. **Couverture à 12 mois glissants**, comme les tests de restauration : un service En service avec
   un RTO cible s'exerce au moins une fois en 12 mois, et chaque périmètre fait un exercice de crise
   dans le même délai. À défaut, relance, sans blocage (SCM-21, décision D3).
5. **Les constats vont au registre d'amélioration continue**, source « Exercice », ou à un problème
   ou un changement relié. Un constat Majeur ne s'accepte pas : il exige une suite (SCM-07,
   SCM-08, décision D4).
6. **Pas de nouvelle preuve NIS 2** : la preuve calculée de la résilience (CAR-19) s'enrichit de
   l'état des exercices, avec ses thématiques et sa route (SCM-24, décision D5).
7. **Le pilotage de la capacité de reconstruction est spécifié avec les exercices** (décision D6) :
   une vue d'ensemble et une vue par service, calculées à la demande, et un **relevé
   hebdomadaire** figé par périmètre, seul historique conservé, d'où se lit l'évolution sur 12 mois
   (SCM-30 à SCM-32).
8. **Tout se calcule**, sans modèle de langage, comme la cartographie : écarts, couverture,
   relances et relevés se testent en CI.

## Conséquences

- Six tables : exercices, participants, services visés, CI exercés, constats, relevés (migration).
  Un test de restauration gagne un lien facultatif vers l'exercice qui l'a enregistré.
- La source d'une amélioration gagne la valeur « Exercice » (CSI-10). CAR-17 et CAR-19 sont
  amendées par renvoi, leurs statuts ✅ inchangés.
- **La thématique 14 (gestion de crise) reste sans preuve calculée.** La preuve de la résilience
  garde ses thématiques ; les exercices de crise y figurent, mais se joignent aux exigences des
  objectifs 13 et 15. Ouvrir la 14 est une suite possible, à décider.
- Le relevé hebdomadaire compte une ligne par périmètre et une pour l'ensemble, soit environ 52
  lignes par an et par périmètre. L'évolution commence au premier relevé : le passé ne se
  reconstitue pas, faute d'historique de la CMDB.
- Une nouvelle entrée de menu, Continuité, dans l'espace Pratiques ; des listes dans Mon travail et
  dans Relances.
- La conduite d'une crise réelle reste celle d'un incident majeur et, s'il est cyber, de ses
  déclarations réglementaires.

## Alternatives envisagées

- **Un volet de Configuration › Résilience**, règles CAR-22 et suivantes, sans nouvelle pratique
  (D1, option B) : écarté. L'exercice a son propre cycle, ses participants et ses constats ;
  ADR-0031 annonçait une pratique à part.
- **Des tests de restauration séparés des exercices** (D2, option B) : écarté, car la même
  restauration se saisirait deux fois.
- **Un programme libre, sans relance** (D3, option B) : écarté. La couverture à 12 mois s'aligne
  sur CAR-17, et NIS 2 attend des exercices réguliers.
- **Des constats internes à l'exercice, sans lien** (D4, option B) : écarté, car un constat sans
  suite suivie se perd.
- **Une nouvelle preuve calculée, type `exercises`, sur les thématiques 13, 14 et 15** (D5,
  option A, celle que recommandait la proposition) : écartée par le mainteneur, qui préfère une
  seule preuve de la résilience, enrichie.
- **Le pilotage spécifié après les exercices** (D6, option A, recommandée) : écarté par le
  mainteneur ; les deux compléments sont spécifiés ensemble.
- **Une note unique de la capacité de reconstruction** : écartée. Une moyenne pondérée cache ce
  qu'elle compte ; chaque mesure garde son numérateur et son dénominateur.
- **Un relevé quotidien** : écarté, car les mesures bougent à l'échelle de la semaine, et un relevé
  par jour multiplierait les lignes par sept sans rien montrer de plus.
- **La main courante d'une crise réelle** : hors champ. La crise réelle se suit déjà comme un
  incident majeur.
