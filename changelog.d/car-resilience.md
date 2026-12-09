### Ajouté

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
