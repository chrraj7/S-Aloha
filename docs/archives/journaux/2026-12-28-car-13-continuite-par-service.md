# 2026-12-28 — Continuité : la liste de continuité des services se calcule un service après l'autre (CAR-13, CAR-18)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la liste de continuité des services (`GET /api/services/continuity`, Configuration › Résilience : durée
  estimée de reconstruction, écarts de continuité, CAR-13, CAR-18) calcule la carte, le plan et les écarts d'un service,
  n'en garde que la ligne de la liste, puis passe au service suivant. Le relevé des durées estimées d'un exercice
  (SCM-20) ne garde que la durée. Le graphe, les fiches des CI et les procédures restent lus une fois pour tous les
  services (#565), par une lecture commune à la préparation des services (SCM-34). Les valeurs ne changent pas.
- **Pourquoi** : la liste gardait à la fois les cartes de tous les services En service et leurs plans entiers (vagues et
  CI nommés). Sur une grande CMDB, où la carte d'un service compte des milliers de CI, elle tenait ainsi en mémoire une
  copie par service de presque toute la CMDB, comme l'onglet Continuité du reporting avant la correction de SCM-34.
- **Vérifié** : test d'API `ResilienceTests.CAR_13_la_continuite_d_un_service_se_libere_avant_le_service_suivant` (six
  services sur la même carte : quand le service suivant se calcule, le plan du précédent n'est plus retenu) ; rouge quand
  tous les plans sont gardés avant d'être remis (`[0, 1, 2, 3, 4, …]` plans encore retenus), vert avec la correction.
  Suite d'API : 640 verts, et les 10 échecs connus des agents SSH et SNMP (conteneur de test sans réseau).
  `python3 scripts/check-docs.py` sans erreur.
- **Commit** : liste de continuité des services calculée un service après l'autre (CAR-13).
