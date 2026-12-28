# 2026-12-28 — #864 : Garde-fous suit un fichier de test renommé

<sub>[← Archives](../readme.md)</sub>

## Un renommage n'est pas une suppression

- **Quoi** : `scripts/garde-fous.py` compare les tests d'un fichier déplacé ou renommé de l'ancien chemin au nouveau, au lieu de le compter supprimé puis ajouté. Un fichier de test déplacé hors des tests reste refusé. Les motifs de l'outillage ne nomment plus le dossier des tests de l'API par son préfixe.
- **Pourquoi** : le lot du code de l'ADR-0033 (#864) renomme les dossiers `tests/SAloha.*`. Sans ce changement, Garde-fous y voyait 150 fichiers de test supprimés, et aucune étiquette ne lève ce contrôle.
- **Preuve** : sur une branche d'essai qui renomme `tests/SAloha.Agent.Tests`, la version de `main` répond « fichier de test supprimé », la nouvelle « aucun garde-fou franchi » ; moins de tests ou d'assertions dans un fichier renommé reste refusé, par la même comparaison que pour un fichier modifié.
- **Fichiers** : `scripts/garde-fous.py`.
- **Documentation** : aucune page ne décrit ce détail.
- **Commit** : #864, Garde-fous.
