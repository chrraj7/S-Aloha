# 2027-01-01 — Agents d'inventaire : date et cause d'une révocation à l'écran (#990)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la colonne « Suivi » de l'onglet « Agents d'inventaire » (`DiscoverySettings.jsx`) affiche, sous l'état,
  la date et la cause d'une révocation (« Révoqué le …, par <gestionnaire> », ou « remplacé par un réenrôlement »
  quand `revokedBy` vaut « Réenrôlement »), la date et l'auteur d'un accord (CFG-59) et la date d'enrôlement.
  Interface seule : `GET /api/discovery/agents` rendait déjà `enrolledAt`, `revokedAt`, `revokedBy`, `approvedAt` et
  `approvedBy`.
- **Pourquoi** : #990 — l'avis GHSA-986x-2v7w-2hgm demande aux gestionnaires de relire les révocations après la mise
  à jour ; l'écran n'affichait que « Révoqué ».
- **Fichiers** : `DiscoverySettings.jsx`, `DiscoverySettings.agents.test.jsx`.
- **Documentation** : CFG-62 (cellule de statut), `agent-d-inventaire.md` § 3.3.
- **Vérifié** : `DiscoverySettings.agents.test.jsx`, nouveau cas — agent révoqué par un gestionnaire, agent remplacé
  par un réenrôlement, agent accordé, et témoin actif jamais soumis à accord, sans mention d'accord ni de révocation.
  Rouge sur `main`, vert avec le changement.
- **Commit** : correction de #990.
