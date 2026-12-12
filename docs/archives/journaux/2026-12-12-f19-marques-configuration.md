# 2026-12-12 — Configuration : deux marques 🔜 de F19 devenues fausses

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans la référence de la gestion de la configuration, la cartographie n'est plus marquée 🔜 (F19 est ✅
  au plan d'action, toutes les règles CAR sont ✅), et la fiche de reconstruction du CI n'a plus « onglet : 🔜 » :
  l'onglet « Reconstruction » existe (`frontend/src/modules/service-configuration-management/pages/ConfigurationItemDetail.jsx`,
  composant `Reconstruction.jsx`, CAR-15 et CAR-17 ✅ depuis le 2026-12-09).
- **Pourquoi** : une marque 🔜 fausse fait croire qu'une fonction manque.
- **Test** : aucun, la documentation seule change ; preuves citées ci-dessus.
- **Documentation** : `docs/reference/practices/service-configuration-management.md`.
- **Commit** : F19, marques de la configuration
