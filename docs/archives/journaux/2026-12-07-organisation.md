# 2026-12-07 — Organisation : identité et heure réglées par l'Admin (F16, spécification)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : nouveau chantier **F16**, décidé et spécifié le même jour.
  [ADR-0029](../../decisions/adr-0029-identite-et-heure-de-l-organisation.md) (proposé) et
  [organisation](../../reference/organisation.md) : 16 règles en lot 3, ORG-01 à ORG-07
  (identité : nom, nom court, logo clair et sombre, message de connexion, contact du support,
  lecture publique) et ORG-10 à ORG-18 (heure : fuseau de l'organisation, dates du calendrier
  jamais converties, « aujourd'hui » côté serveur, affichage et saisie, services sans fuseau,
  calendrier ouvré par défaut, découverte, résumé quotidien à heure fixe).
- **Constats à l'origine** (`main` d4a2b4e) : « S-Aloha » écrit en dur dans le titre, le panneau,
  la page de connexion et l'objet des courriels ; aucun logo ; « aujourd'hui » calculé en UTC
  (une vingtaine d'appels, dont le retard « à partir du lendemain ») ; affichage au fuseau du
  navigateur, dates sans heure comprises (la veille à l'ouest de Greenwich) ; un service sans
  fuseau compte ses SLA en UTC ; découverte réglée par `Discovery:TimeZone` ; résumé quotidien
  en 24 heures glissantes. À Papeete, une action passe « en retard » à 14 h le jour de son
  échéance.
- **Décisions du mainteneur** : co-marquage, le lien « Code source · AGPLv3 » ne se règle pas ;
  heures au fuseau de l'organisation pour tous ; services sans fuseau au fuseau de
  l'organisation ; sans réglage, rien ne change à l'écran ; identité réglementaire plus tard ;
  étape « Heure » avant le lancement, « Identité » ensuite ; pas de nom d'organisation dans la
  démonstration pour les captures de décembre ; objet des courriels « <nom court> : … » ; heure
  du résumé quotidien réglée par l'Admin seul.
- **Pourquoi** : que chacun reconnaisse l'outil de son organisation, et que « aujourd'hui »,
  « en retard » ou une heure affichée désignent la même chose pour tous, quel que soit le poste.
- **Suite** : étape 1a « Heure » (ORG-10 à ORG-18), puis 1b « Identité » (ORG-01 à ORG-07) ;
  à vérifier en 1a : tzdata dans l'image de l'API, échéances SLA stockées ou recalculées.
- **Documentation** : `docs/decisions/` (ADR-0029, index), `docs/reference/organisation.md`,
  `docs/reference/processus/readme.md` (synthèse : 456 ✅, 16 🔜),
  `docs/reference/administration.md`, `docs/reference/exploitation.md`, `docs/readme.md`,
  `docs/plan-action.md`
- **Commit** : spécification de l'organisation (F16)
