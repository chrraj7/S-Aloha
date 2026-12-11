# 2026-12-11 — L'application mobile lit l'organisation

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) lit `GET /api/organisation` au lancement,
  avant la connexion (S-Aloha Mobile#13, issue #8 close) : écran de connexion co-marqué quand
  l'organisation a réglé son identité (logo, sombre d'abord puis clair, gardé dans ses proportions ;
  nom, « with S-Aloha » ; message ; contact du support en actions courriel, téléphone et lien), nom
  court dans l'en-tête de l'accueil ; « Source code · AGPLv3 » devient un lien. Sans réglage, ou face
  à la v1.1.1 qui n'a pas la route (404), les écrans restent ceux de S-Aloha (ORG-02).
- **Vérifié** : client de l'application exécuté par Node.js contre de vraies API (`edge` sans réglage,
  v1.1.1, serveur injoignable, puis `edge` réglée par l'API d'administration avec un logo) ; export
  web de l'application capturé en 390 × 844 (logo carré et logo large, v1.1.1). Les écrans n'ont pas
  été lancés sur un appareil.
- **Reste** : l'application n'affiche encore aucune heure ; la règle du fuseau (ORG-11, ORG-13) est
  écrite dans son architecture et attend le premier écran qui en montre une.
- **Documentation** : `docs/plan-action.md` (actions en attente, § F16), `docs/reference/produit.md`
- **Commit** : L'application mobile lit l'organisation
