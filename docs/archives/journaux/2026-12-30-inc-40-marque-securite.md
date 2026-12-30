# 2026-12-30 — Incidents : la marque « sécurité » reste tant qu'une déclaration est en cours (INC-40, INC-43)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'enregistrement d'un incident refuse (400) de retirer la marque « sécurité » tant qu'une de ses
  déclarations réglementaires n'est ni Close ni Non requise, et cite leurs références. Un incident qualifié la gardait
  déjà.
- **Pourquoi** : une déclaration créée à la main laisse la qualification vide. La marque se retirait alors,
  l'incident se clôturait malgré la déclaration (le contrôle d'INC-43 ne vise qu'un incident marqué), et la
  déclaration ne se modifiait plus : notification et rapport final ne pouvaient plus être consignés (#924).
- **Fichiers** : `IncidentsController.cs`, `RegulatoryNotificationsTests.cs`.
- **Documentation** : `docs/reference/processus/gestion-des-incidents.md` (INC-40).
- **Vérifié** : le test échoue sur `main` (marque retirée : 200) et passe avec la correction ; témoin : sans
  déclaration, la marque se retire encore ; suite d'API complète.
- **Commit** : correction de #924, marque « sécurité » gardée par une déclaration en cours (INC-40, INC-43).
