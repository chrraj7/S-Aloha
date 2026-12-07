# 2026-12-07 — Organisation (F16, 1a-1) : l'heure de l'organisation côté API

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : première étape de code du chantier [F16](../../plan-action.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-identite-et-heure-de-l-organisation.md)) ; cinq règles faites,
  ORG-10, ORG-12, ORG-15, ORG-17 et ORG-18.
  - **Réglage** : table `OrganisationSettings` (une ligne, migration `OrganisationSettings`), créée au
    démarrage avec `Discovery:TimeZone`, sinon `Europe/Paris` ; `GET/PUT /api/admin/settings/organisation`
    (Admin : fuseau IANA, calendrier ouvré par défaut, heure du résumé ; tracé au journal d'audit),
    `GET /api/organisation` (sans connexion, le fuseau seul à cette étape), `GET /api/organisation/calendar`
    (calendrier par défaut, pour l'étape 1a-2) ; composant « Heure de l'organisation » de la page Santé.
  - **Horloge de l'organisation** (`OrganisationClock`) à la place de `DateTime.UtcNow.Date` : console,
    reporting (périodes, tolérances, regroupement par mois), retards des actions, des jalons et des
    demandes, revues, journal d'audit, année des références, date de revue par défaut. Une date du
    calendrier, rangée à minuit UTC, se compare à la date du jour de l'organisation ; un instant
    (l'échéance d'une demande) à minuit de l'organisation.
  - **SLA** : un service sans fuseau compte dans celui de l'organisation. **Découverte** : fuseau relu à
    chaque passage, l'ancien repli silencieux sur UTC retiré. **Résumé quotidien** : à l'heure réglée.
- **Pourquoi** : à Papeete, une action passait en retard à 14 h le jour même de son échéance ; un
  service sans fuseau lisait ses heures ouvrées en UTC ; le résumé quotidien dérivait d'un jour à l'autre.
- **Vérifié** : l'image de l'API (`aspnet:10.0`, Ubuntu 24.04) porte tzdata 2026f ; les échéances SLA sont
  calculées à la création et gardées, ORG-15 vaut donc pour les incidents créés après la mise à niveau.
- **Tests** : `OrganisationClockTests` (Papeete, Nouméa, Paris été et hiver, heure d'été qui saute
  minuit, heure du résumé, service sans fuseau) et `OrganisationTests` (lecture publique, réglage et
  refus, journal, Santé ; une action due le 7 décembre à Papeete, avec une horloge fixe : pas en
  retard à 14 h le 7, en retard à minuit le 8) ; suite de l'API au vert ; instantané OpenAPI : deux vues
  ajoutées, aucun contrat changé.
- **Suite** : étape 1a-2, l'interface (affichage et saisie au fuseau de l'organisation, page
  Administration › Organisation, calendrier par défaut d'un service, exports).
- **Documentation** : `docs/reference/organisation.md`, `processus/readme.md` (synthèse : 461 ✅, 11 🔜),
  `administration.md`, `exploitation.md` (`Discovery:TimeZone`), `base-de-donnees.md`,
  `docs/plan-action.md`, note `changelog.d/org-10-18.md`
- **Commit** : heure de l'organisation côté API (ORG-10, ORG-12, ORG-15, ORG-17, ORG-18)
