# ADR-0035 — Sompitra, stockage fourni pour les pièces jointes

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-29
- **Statut** : accepté — remplace le stockage de référence de l'[ADR-0020](adr-0020-pieces-jointes-s3-et-smtp-configurables.md)
- **Décideur** : Leipa

## Contexte

L'[ADR-0020](adr-0020-pieces-jointes-s3-et-smtp-configurables.md) range les pièces jointes dans un
stockage compatible S3, avec Garage fourni en référence. Tafarina n'en demande que trois choses :
déposer, lire et supprimer un fichier. Garage est fait pour une grappe de nœuds répartis : pour un
seul disque, il faut quand même un secret RPC, un fichier de configuration, un agencement, un bucket,
une clé et ses droits, soit six commandes avant le premier dépôt, et une base de métadonnées à
sauvegarder avec les fichiers.

## Décision

1. **Tafarina fournit [Sompitra](https://github.com/tafarina-project/sompitra)**, un moteur S3 écrit en
   Rust pour ce besoin, dans son propre dépôt, à la place de Garage. Il se met en service avec une clé
   secrète.
2. **Le reste de l'ADR-0020 demeure** : Tafarina parle S3, et tout stockage compatible reste possible,
   Garage compris, exploité à part et réglé dans la console.
3. **Une installation existante garde ses fichiers** : l'exploitation décrit leur reprise.

## Conséquences

- Un fichier par objet, avec sa description : la sauvegarde est la copie d'un volume, et une commande
  contrôle que tout est intact.
- Un seul service, un seul disque : pas de réplication. Qui en veut une garde un stockage qui la fait.
- Nous maintenons un composant qui garde des fichiers irremplaçables. Son code est jeune : ses essais
  couvrent les arrêts brutaux du service, pas une vraie coupure de courant.
- Il reste un conteneur de plus à côté de l'API, facultatif comme avant.

## Alternatives envisagées

- **Garder Garage** — rien à écrire, et déjà sobre (40 Mo de mémoire après 200 fichiers), mais une mise en service et des
  montées de version pensées pour une grappe.
- **Versity S3 Gateway** — un fichier par objet et une mise en service simple aussi, sans code à
  maintenir ; écarté pour tenir un moteur au plus près du besoin.
- **Fichiers sur un volume de l'API** — aucun conteneur de plus, mais lie l'API à un disque : écarté
  par l'ADR-0020, sans changement.
