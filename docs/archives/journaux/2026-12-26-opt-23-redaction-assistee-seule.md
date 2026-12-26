# 2026-12-26 — Rédaction assistée activée seule : le conteneur lit les réglages du modèle (OPT-23, #834)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la route interne des réglages du modèle de langage (`GET /internal/language-model`) et de la trace de ses
  appels (`POST /internal/language-model/calls`) s'ouvre au conteneur `features` dès que la CMDB assistée **ou** la
  rédaction assistée est activée, et non plus la seule CMDB assistée. Référence (`fonctionnalites-optionnelles.md` § API,
  `architecture.md`) mise à jour.
- **Pourquoi** : la rédaction assistée exige le modèle comme la CMDB assistée (OPT-03). Activée seule, l'écran
  d'administration la disait « Activée », dépendance au vert, mais le conteneur recevait 403 en lisant les réglages :
  aucun brouillon ne se faisait, et la trace de l'appel était refusée aussi.
- **Vérifié** : test d'API
  `LanguageModelSettingsTests.OPT_23_la_redaction_assistee_seule_activee_lit_aussi_les_reglages` (rédaction assistée
  seule activée : lecture 200, clé comprise ; toute fonctionnalité du catalogue qui exige le modèle ouvre la route),
  rouge sur `main` 9bfa5df (403), vert avec la correction ; le test existant garde le 403 quand aucune n'est activée.
  `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #834.
