# 2026-12-28 — #864 : Garde-fous admet un retrait décidé

<sub>[← Archives](../readme.md)</sub>

## Une étiquette pour un composant qui quitte le dépôt

- **Quoi** : avec l'étiquette `retrait-decide`, posée par le mainteneur, `scripts/garde-fous.py` admet la suppression de fichiers de test entiers et les nomme dans son compte rendu. Moins de tests ou d'assertions dans un fichier gardé, un test désactivé, l'outillage modifié : tout cela reste refusé, avec ou sans l'étiquette.
- **Pourquoi** : décision du mainteneur du 2026-12-28 : l'agent d'inventaire sort du dépôt pour le dépôt `tafarina-agents`, avec ses tests. Aucune étiquette ne levait ce contrôle ; le mainteneur a demandé que le contrôle apprenne d'abord à accepter un retrait décidé.
- **Preuve** : sur une branche d'essai qui supprime les tests de l'agent et retire une assertion ailleurs, le contrôle refuse les deux sans l'étiquette ; avec elle, il admet les fichiers supprimés et refuse toujours l'assertion retirée.
- **Fichiers** : `scripts/garde-fous.py`.
- **Documentation** : `CONTRIBUTING.md`.
- **Commit** : #864, Garde-fous, retrait décidé.
