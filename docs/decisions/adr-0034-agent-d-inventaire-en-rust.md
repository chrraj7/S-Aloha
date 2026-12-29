# ADR-0034 — Agent d'inventaire : exécutable autonome en Rust, rapport HTTPS sortant vers le sas, enrôlement par jeton de périmètre

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-29
- **Statut** : accepté — remplace [ADR-0026](adr-0026-agent-d-inventaire-nomade.md)
- **Décideur** : Leipa

## Contexte

La découverte de Tafarina est sans agent : elle ne voit que ce qui est joignable depuis le réseau
où tourne l'API. L'[ADR-0026](adr-0026-agent-d-inventaire-nomade.md) a donc prévu un agent léger
pour les postes qu'elle n'interroge pas (pare-feu entrant, pas de compte WinRM ou SSH), écrit en
.NET, le langage de l'API, pour ne pas ajouter un second langage au dépôt pour un seul composant.

Depuis le 2026-12-28, l'agent a son propre dépôt,
[tafarina-agents](https://github.com/tafarina-project/tafarina-agents). Il ne partage aucun code
avec l'API, dont il ne connaît que deux routes : l'argument qui avait fait choisir .NET ne tient
plus. Son coût, lui, reste : l'agent tourne en permanence sur chaque poste et embarque tout
l'environnement d'exécution de .NET. Pour un relevé d'inventaire sur la même machine, l'agent 1.4.0
occupe 70 Mo de mémoire et son binaire pèse 40 Mo ; réécrit en Rust, 8 Mo et 3 Mo.

## Décision

1. **Un exécutable autonome, écrit en Rust**, dans le dépôt `tafarina-agents`, pour Windows x64 et
   Linux x64, installé comme service (service Windows, unité systemd) sous un compte sans
   privilège. Sous Linux, il est lié statiquement : il ne dépend ni de la distribution ni de sa
   version.
2. **Rien ne change pour un agent installé** : mêmes commandes, emplacements, configuration,
   identité et rapport. Il se met à jour en remplaçant le binaire, sans réenrôler le poste.

Les autres points de l'ADR-0026 sont repris tels quels :

3. **Il collecte l'inventaire du poste et rien d'autre** : nom, système, constructeur, modèle,
   numéro de série, interfaces, logiciels installés, services. Aucune donnée d'utilisateur : ni
   compte connecté, ni fichiers, ni navigation.
4. **Il appelle, il n'écoute pas** : un rapport en HTTPS sortant, au démarrage du service puis
   toutes les 24 heures par défaut (de 1 à 168, par périmètre), avec un aléa. Le rapport arrive
   dans le sas comme un actif découvert de source « Agent » et suit la même réconciliation.
5. **Sur le réseau de l'organisation seulement**, sur site ou par son VPN : les routes de l'agent
   ne s'exposent pas sur Internet. Un poste qui ne revient jamais sur le réseau n'est pas inventorié.
6. **Enrôlement en deux temps** : un gestionnaire crée un jeton d'enrôlement pour un périmètre
   (durée, nombre d'usages, révocable) ; l'agent l'échange une fois contre une identité propre, qui
   ne sert qu'à déposer ses rapports et se révoque seule.
7. **Distribution sans certificat payant** : binaires publiés avec leurs sommes SHA-256 et une
   attestation de provenance de la CI. Aucune signature de code : l'organisation qui en veut une
   signe avec son propre certificat. Pas de mise à jour automatique ; l'API signale les agents en
   retard.

La spécification est dans [gestion de la configuration](../reference/processus/gestion-de-la-configuration.md#5-règles-de-gestion)
(CFG-58 à CFG-64), les preuves NIS 2 dans
[conformité NIS 2](../reference/processus/conformite-nis2.md#5-règles-de-gestion) (NIS-25).

## Conséquences

- Qui contribue à l'agent a besoin de la chaîne d'outils de Rust, et ses dépendances se suivent à
  part de celles de l'API. La logique d'inventaire existe en deux langages, dans l'agent et dans les
  collecteurs SSH et WinRM : une correction de l'un se reporte à la main dans l'autre.
- Un certificat de serveur doit porter son nom dans les noms alternatifs (SAN), comme l'exigent les
  navigateurs ; l'agent en .NET acceptait encore un nom porté par le seul « CN ».
- Sous Linux, l'agent résout les noms par `/etc/hosts` et le DNS, sans les autres modules du poste
  (mDNS, annuaire).
- Sans signature Authenticode, Windows SmartScreen avertit à l'exécution manuelle du binaire ; un
  déploiement par les outils de l'organisation n'est pas concerné.

## Alternatives envisagées

- **Garder .NET** — aucun travail, mais 40 Mo de binaire et 70 Mo de mémoire par poste pour un
  service qui envoie un rapport par jour.
- **Agents existants** (osquery, agent GLPI) dont l'API lirait les rapports — une dépendance de plus
  à installer et à suivre, et des formats qui ne sont pas ceux du sas.
- **Jeton de périmètre utilisé pour chaque rapport** — une fuite exposerait tout le périmètre
  jusqu'à la révocation, qui couperait tous les agents à la fois.
- **Exposer les routes de l'agent sur Internet** — écarté le 2026-12-05, décision maintenue.
