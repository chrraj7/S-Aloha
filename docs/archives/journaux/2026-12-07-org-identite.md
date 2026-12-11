# 2026-12-07 — Organisation (F16, 1b) : l'identité de l'organisation

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dernière étape de code du chantier [F16](../../plan-action.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-identite-et-heure-de-l-organisation.md)), après l'heure côté API
  ([journal](2026-12-07-org-heure-api.md)) et côté interface ([journal](2026-12-07-org-heure-interface.md)) ;
  les sept règles de l'identité faites, ORG-01 à ORG-07 : toutes les règles spécifiées sont faites
  (472 ✅).
  - **API** : nom, nom court, message de connexion et contact du support dans `OrganisationSettings` ;
    logos dans une table à part (`OrganisationLogos`, un par thème), migration `OrganisationIdentity`.
    `LogoImage` reconnaît le PNG et le WebP (VP8, VP8L, VP8X) sur leur signature et lit leurs dimensions
    dans l'en-tête, sans bibliothèque ; le SVG et tout autre format sont refusés. `GET /api/organisation`
    rend l'identité publique, `GET /api/organisation/logo` sert un logo avec son type, `nosniff` et un
    cache long tant que son empreinte ne change pas. `PUT /api/admin/settings/organisation` laisse
    inchangé un champ absent : chaque carte de la page s'enregistre à part.
  - **Courriels** : objet « <nom court> : … » (« S-Aloha » sans réglage), essai compris ; pied qui nomme
    S-Aloha et le support.
  - **Interface** : `core/organisation.js` garde l'organisation lue sans connexion et la relit après un
    réglage ; `OrganisationBrand.jsx` porte le co-marquage — logo à la place de l'emblème dans le rail, le
    tiroir et la barre mobile, nom en tête du panneau avec « S-Aloha » dessous, titre de l'onglet
    (« Papeete · S-Aloha »), carte de connexion (logo du thème, nom, « avec S-Aloha », message, support),
    contact du support sur les pages d'erreur. Le panneau de marque de la connexion et le lien « Code
    source · AGPLv3 » ne changent pas. Administration › Organisation : carte « Identité » avec dépôt et
    retrait des logos, et aperçu du panneau et de la carte de connexion en clair et en sombre.
- **Pourquoi** : que chacun reconnaisse l'outil de son organisation, sans effacer S-Aloha (co-marquage,
  décision du 2026-12-07 ; le lien vers le code source est dû à l'AGPL).
- **Relevé en cours de route, corrigé dans la même PR** : les courriels de notification donnaient
  encore les heures en UTC (désormais celles de l'organisation, fuseau nommé) ; le filtre « Référence »
  du journal d'audit, sensible à la casse, ne trouvait pas un réglage (« Organisation », « Messagerie »).
- **Tests** : API, `OrganisationTests` (identité réglée, bornes et formats refusés, champ absent
  inchangé, lecture publique limitée à ses champs ; logo SVG renommé en `.png`, trop petit, trop grand,
  trop lourd, thème inconnu, refusés ; PNG et WebP acceptés sur leur signature, servis avec `nosniff` ;
  retrait ; journal sans contenu) et `PlatformSettingsTests` (objet du courriel d'essai) ; interface,
  `core/organisation.identite.test.jsx` (sans réglage rien ne change, onglet, panneau, connexion et lien
  du code source, logo par thème, lien du support http(s) seulement, page d'erreur, page
  d'administration).
- **Documentation** : `docs/reference/organisation.md`, `processus/readme.md` (synthèse : 472 ✅, aucune
  🔜), `frontend.md`, `administration.md`, `base-de-donnees.md`, `securite.md`, `regles-metier.md`
  (SOC-22), `docs/plan-action.md`, note `changelog.d/org-01-07.md`
- **Suite** : une capture d'Administration › Organisation (à la demande du mainteneur), une issue dans
  S-Aloha Mobile pour lire le nom et le logo ; l'identité réglementaire (étape 2) avec un besoin réel.
- **Commit** : identité de l'organisation (ORG-01 à ORG-07), PR #525
