# 2026-12-28 — Menu : Reconstruction et Cartographie en tête

<sub>[← Archives](../readme.md)</sub>

## Un ordre qui suit la promesse du produit

- **Quoi** : deux espaces de plus dans le rail, Reconstruction et Cartographie, placés avant la Conformité et les Pratiques ; leurs pages sont des entrées de premier rang, chacune avec sa description et son icône. « Résilience » s'appelle « Ordre de reconstruction » au menu ; le catalogue des services rejoint la Cartographie, les accords restent dans les Pratiques ; la capacité de reconstruction passe en deuxième dans le Pilotage.
- **Pourquoi** : décision du mainteneur du 2026-12-28 : la continuité et la reconstruction d'abord, ce sur quoi elles se calculent ensuite, les pratiques ITIL après ; en français, avec les seules pages qui existent.
- **Fichiers** : `frontend/src/modules/registry.js`, `frontend/src/core/navigation.js`, `frontend/src/core/components/icons.jsx`, tests de navigation et du rail.
- **Preuve** : les tests de navigation décrivent le nouveau menu (ordre du rail, pages à plat, espace de rattachement de chaque adresse, chemins de la palette, icônes distinctes) et échouent sur `main`.
- **Limite** : la pastille « Assisté » s'affiche désormais à côté de « CMDB assistée », devenue une entrée de premier rang. Le menu n'a pas été regardé dans un navigateur : les tests de rendu passent, aucune capture n'a été prise. L'ADR-0027 décrit l'ancien ordre des espaces ; son principe (un rail d'espaces, un panneau) ne change pas.
- **Documentation** : `frontend.md` (NAV-01, registre, table des routes), `cartographie-et-resilience.md`, pratique de la continuité ; note `changelog.d/menu-reconstruction.md`.
- **Commit** : menu.
