# 2026-12-28 — #864 : le guide de mise à jour dit qui crée l'extension `vector`

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la voie « restaurer dans une base neuve » du guide de mise à jour vers la 2.0.0 précise que
  la sauvegarde recrée l'extension `vector`, et qu'un rôle `tafarina` sans ce droit (PostgreSQL tenu hors du
  compose) doit trouver l'extension déjà créée.
- **Pourquoi** : le guide a été suivi sur une installation d'essai tenue hors du compose ; il a tenu, à ce
  point près.
- **Fichiers** : `docs/reference/exploitation.md`.
- **Commit** : #864, guide de mise à jour.
