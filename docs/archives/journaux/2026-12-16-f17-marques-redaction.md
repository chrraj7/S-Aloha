# 2026-12-16 — Rédaction assistée : deux marques « à venir » devenues fausses

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans la référence des incidents, la cellule de statut d'INC-19 marque ✅ le brouillon d'article à
  la demande (RED-01, RED-02) au lieu de 🔜 ; dans la référence de l'interface, l'espace **Assistance** a
  désormais sa section « Rédaction assistée » (réglages, Admin), au lieu de « (🔜, F17) y aura sa section ».
- **Pourquoi** : RED-01 et RED-02 sont ✅ depuis le code de F17 (API, conteneur et interface, 2026-12-08) ; la
  section existe dans `frontend/src/modules/registry.js` (`id: 'drafting'`). Les deux mentions étaient restées à
  leur état d'avant.
- **Vérifié** : `grep -nE "^\| RED-0[12] " docs/reference/redaction-assistee.md` montre les deux règles ✅ ; tests
  `AssistedDraftingTests.RED_02_RED_04_…` (API) et `AssistedDraftingTests.RED_01_RED_06_…` (conteneur) sur `main` ;
  `python3 scripts/check-docs.py` sans erreur. Aucun code touché.
- **Commit** : marques fausses de la rédaction assistée, F17 (plan d'action, point 3).
