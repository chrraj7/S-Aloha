# 2026-12-22 — Version 1.3.0 publiée ; le journal des versions corrigé sur l'agent d'inventaire

<sub>[← Archives](../readme.md)</sub>

- **Publication** (décision du mainteneur du 2026-12-22 : « ok pour 1.3.0, tague et publie la
  v1.3.0 », geste fait par la session locale à sa demande) :
  - #811 fusionnée (`4af53eea`) ; `main` verte sur ce commit (CI, CodeQL), aucune issue `main-rouge` ;
  - tag `v1.3.0` posé sur `4af53eea` ; Publication verte : les cinq images en `v1.3.0`, tirées
    anonymement, à la révision `4af53eea` ; `latest` pointe sur la 1.3.0 ;
  - release « S-Aloha 1.3.0 » publiée, marquée dernière version ; Agent d'inventaire vert : trois
    fichiers joints, sommes SHA-256 justes, `saloha-agent version` rend 1.3.0, une attestation de
    provenance par archive (lue par l'API : la commande `gh attestation` manque à gh 2.46).
- **Correction** : le journal des versions disait l'agent d'inventaire « inchangé, rien à
  redéployer ». Son code est bien identique à celui de la 1.2.0 (`agent/` et les routes de l'API
  sans différence entre les deux tags), mais ses archives sont republiées sous le numéro 1.3.0, et
  la console signale un agent d'une version antérieure à l'API (CFG-62). Le résumé et « Mise à
  jour » le disent maintenant ; les notes de la release ont été corrigées de même, après
  publication.
- **Ce que le tag contient** : le journal des versions d'avant cette correction. La section
  `[1.3.0]` de `main` fait foi.
- **Documentation** : `CHANGELOG.md`
- **Commit** : Journal des versions 1.3.0, l'agent d'inventaire
