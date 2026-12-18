# 2026-12-18 — Spécifie la gestion de la continuité des services (F20) : SCM-01 à SCM-33, ADR-0032 proposé

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : spécification du chantier **F20**, une nouvelle pratique, la gestion de la continuité des services
  ([document de pratique](../../reference/processus/gestion-de-la-continuite-des-services.md), 20 règles SCM en lot 3,
  [ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md) proposé, chantier
  [F20](../../plan-action.md#gestion-de-la-continuité-des-services-f20)). Les exercices de reprise et de crise ont
  un programme annuel et un cycle (Planifié, Préparé, Réalisé, Clos, Annulé). Une Reprise se mesure, service par
  service, contre les RTO et RPO cibles et la durée estimée, et enregistre les tests de restauration de ses CI.
  Les constats vont au registre d'amélioration continue (source « Exercice »), à un problème ou à un changement.
  Chaque service avec un RTO cible doit être exercé tous les 12 mois, et chaque périmètre faire un exercice de
  crise dans le même délai. La preuve calculée de la résilience s'enrichit des exercices. Le pilotage de la
  capacité de reconstruction donne une vue d'ensemble, une vue par service et un relevé hebdomadaire, d'où se
  lit l'évolution sur 12 mois.
- **Pourquoi** : suite décidée par le mainteneur le 2026-12-09, après F19 : le suivi des exercices et le pilotage
  de la capacité de reconstruction. La proposition (#735) posait six décisions.
- **Décisions du mainteneur** (2026-12-18) : options recommandées pour la pratique à part, les tests de
  restauration enregistrés par l'exercice, la couverture à 12 mois et les constats au registre d'amélioration ;
  autre option pour la preuve NIS 2 (CAR-19 enrichie plutôt qu'une nouvelle preuve, la thématique 14 restant sans
  preuve calculée) et pour le pilotage (spécifié avec les exercices, et non après).
- **Documentation** : `docs/reference/processus/gestion-de-la-continuite-des-services.md`,
  `docs/decisions/adr-0032-gestion-de-la-continuite-des-services.md` et l'index des décisions,
  `regles-metier.md` (préfixe, pratiques, schéma), `processus/readme.md` (synthèse : 507 ✅, 21 🔜),
  `cartographie-et-resilience.md` (renvois de CAR-17 et CAR-19), `processus/amelioration-continue.md` (source
  « Exercice », liens), `processus/gestion-des-niveaux-de-service.md` et `processus/conformite-nis2.md` (liens),
  `frontend.md` (navigation cible), `glossaire.md`, `docs/plan-action.md` (§ F20, état).
- **Suite** : étape 1, le modèle et l'API.
- **Commit** : spécification de la gestion de la continuité des services (SCM-01 à SCM-33, ADR-0032)
