# 2026-12-07 — Organisation (F16, 1a-2) : l'heure de l'organisation côté interface

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : seconde étape de code du chantier [F16](../../plan-action.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-identite-et-heure-de-l-organisation.md)), après l'API
  ([journal](2026-12-07-org-heure-api.md)) ; quatre règles faites, ORG-11, ORG-13, ORG-14 et ORG-16 :
  l'heure de l'organisation est faite, restent les sept règles de l'identité (étape 1b).
  - **Fuseau de l'organisation dans l'interface** : lu sans connexion (`GET /api/organisation`) avant le
    premier affichage (`core/organisation.js`), l'heure du poste à défaut de réponse ; toutes les
    fonctions de date de `core/fields.js` le portent. Un **instant** s'affiche dans ce fuseau, suivi du
    décalage quand celui du poste diffère (« 09:12 UTC+1 ») ; une **date du calendrier** a ses propres
    fonctions (`calendarFr`…) et n'est jamais convertie ; l'échéance d'une demande, jour saisi ou
    instant calculé, a la sienne (`dueDateFr`).
  - **Saisie** : les champs « date et heure » (formulaires, périodes de gel, prise de connaissance d'un
    incident, envoi d'une déclaration) se lisent à l'heure de l'organisation et le disent sous le champ
    (« Heure de Paris »).
  - **Jours de l'organisation** : « aujourd'hui » (retards, revues échues, fins de support), les
    périodes du reporting et du journal d'audit, le calendrier des changements (semaines de
    l'organisation) et l'échelle des changements à venir.
  - **Administration › Organisation**, carte « Heure » : fuseau dans une liste avec recherche, heure de
    l'organisation, calendrier ouvré par défaut, heure du résumé quotidien ; appliqué dès
    l'enregistrement. Le formulaire d'un nouveau service est prérempli de ce calendrier.
  - **Exports CSV** du reporting et du journal d'audit : heures dans le fuseau de l'organisation, nommé
    dans l'en-tête de la colonne.
- **Pourquoi** : à Papeete, une échéance du 7 décembre s'affichait le 6 ; dans une équipe répartie
  entre Paris et Mahajanga, une même heure affichée ne désignait pas le même instant.
- **Relevé en cours de route, corrigé dans la même PR** : côté API, quatre calculs de jour étaient
  encore en UTC (relances datées, semaine en cours et SLA à revoir du tableau de bord, preuve NIS 2
  de la découverte) ; l'échéance d'une demande saisie au jour, rangée à minuit UTC, passait en retard
  dès ce jour-là à l'ouest de Greenwich : elle se compare désormais à la date du jour, et une
  échéance calculée à minuit de l'organisation.
- **Tests** : interface, `core/organisation.test.jsx` (Paris et un poste à Antananarivo, Papeete,
  Nouméa, Kolkata, heure d'été ; formulaire, fiche, export, page Administration › Organisation,
  préremplissage d'un service) et le calendrier des changements à Nouméa ; `coherence.f15.test.js`
  refuse désormais le jour en UTC et l'heure du poste hors de `core/fields.js` ; suite complète
  au vert, et aussi avec un poste réglé sur Pacific/Tahiti, sauf un test qui ne règle pas de fuseau
  d'organisation et attend donc la date du poste. API, `OrganisationTests` (demande échue un jour
  saisi à Papeete, export du journal à Nouméa) et `OrganisationClockTests` (échéance saisie ou
  calculée, à l'ouest et à l'est).
- **Documentation** : `docs/reference/organisation.md`, `processus/readme.md` (synthèse : 465 ✅,
  7 🔜), `frontend.md`, `administration.md` (ADM-31), `reporting.md` (REP-08),
  `processus/gestion-des-demandes.md` (REQ-30), `processus/gestion-des-niveaux-de-service.md`
  (fuseau par défaut d'un service), `docs/plan-action.md`, note `changelog.d/org-11-16.md`
- **Commit** : heure de l'organisation côté interface (ORG-11, ORG-13, ORG-14, ORG-16), PR #524
