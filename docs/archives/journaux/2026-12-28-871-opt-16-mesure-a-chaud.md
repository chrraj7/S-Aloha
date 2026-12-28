# 2026-12-28 — #871 : le test du délai de 2 s (OPT-16) se mesure à chaud

<sub>[← Archives](../readme.md)</sub>

## Sortir le démarrage à froid de la mesure

- **Quoi** : `OPT_16_un_delai_depasse_rend_une_reponse_vide_en_2_secondes` fait un premier appel, qui aboutit, avant de mesurer l'appel coupé. Le conteneur factice « lent » attend 30 s au lieu de 5 ; la durée mesurée doit tenir entre 1,9 s et 5 s (3,5 s avant).
- **Pourquoi** : le test a fait échouer la CI de `main` deux fois le 2026-12-28, sur deux commits sans rapport (`00b4fdc`, job « Couverture », #869 ; `ad6f924`, job « API (.NET) », #871), avec 4 s et 5 s relevés, puis est passé à la relance. La mesure englobait le premier accès à la base d'une API tout juste démarrée (`FeatureGate`), que `FeaturesClient` fait avant d'armer son délai : sur un runner chargé, ce démarrage dépassait seul la borne haute.
- **Ce que le test prouve toujours** : la réponse vide ne revient pas avant 2 s, elle revient bien avant celle du conteneur, et le journal porte « délai de 2 s dépassé ».
- **Fichiers** : `tests/SAloha.Api.Tests/FeaturesClientTests.cs`.
- **Limite** : la cause est lue dans le code, pas mesurée ; le test reste une mesure de temps. Aucun code du produit ne change.
- **Commit** : #871.
