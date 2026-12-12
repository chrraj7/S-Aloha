# 2026-12-12 — Vocabulaire : noms des rôles, journal d'audit lisible

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `core/roles.js` porte les noms d'écran des rôles ; les pages Utilisateurs et Périmètres
     les emploient (liste, filtre, correspondance des groupes, affectations), la valeur technique
     restant celle de l'API ;
  2. le journal d'audit traduit le champ d'une modification par les libellés des configurations
     des pratiques, comme l'historique d'une fiche, et écrit une valeur de date à l'heure de
     l'organisation ; un champ inconnu garde son nom technique.
- **Pourquoi** : audit de design du 2026-12-11, lot 7 (A20, A51). La page où l'on attribue les
  rôles n'employait pas les noms que l'utilisateur lit sur sa console ; le journal d'audit
  écrivait `ownerId` et des dates ISO.
- **Reste du lot 7**, qui demande des décisions du mainteneur : sous-titres des pages sans
  « (ITIL) », « Coupée » ou « Désactivée », intitulés du menu, tuile « À suivre » de la console ;
  et les émojis à remplacer par des icônes (A19).
