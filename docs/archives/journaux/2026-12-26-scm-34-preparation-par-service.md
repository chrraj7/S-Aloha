# 2026-12-26 — Continuité : la préparation des services se calcule un service après l'autre (SCM-34, SCM-33)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la préparation des services (SCM-34 : carte, plan de reconstruction, CI sans procédure, CI sans test de
  restauration récent) se calcule un service après l'autre et se remet aussitôt à l'appelant, qui n'en garde que ce
  dont il a besoin. Le graphe, les fiches des CI, les procédures et les tests de restauration restent lus une fois pour
  tous les services (#565). L'indice et les niveaux de l'onglet Continuité du reporting (SCM-33), du poste de pilotage
  de la capacité de reconstruction et de la preuve NIS 2 n'en gardent qu'une ligne par service ; le relevé hebdomadaire
  (SCM-32), une ligne de relevé. Les valeurs ne changent pas.
- **Pourquoi** : la préparation gardait à la fois les cartes de tous les services En service, leurs plans et leurs
  listes de noms. Sur une grande CMDB, où la carte d'un service compte des milliers de CI, l'onglet Continuité tenait
  ainsi en mémoire une copie par service de presque toute la CMDB.
- **Vérifié** : test d'API `ResilienceTests.SCM_34_la_preparation_d_un_service_se_libere_avant_le_service_suivant`
  (six services sur la même carte : quand le service suivant se prépare, la préparation du précédent n'est plus
  retenue) ; rouge quand toutes les préparations sont gardées avant d'être remises, vert avec la correction. Mesure
  jetable sur 6 000 CI en couches et 60 services de 2 000 CI de carte environ, trois appels de l'onglet Continuité :
  même réponse, mémoire retenue au plus haut de l'appel d'environ 48 Mo au-dessus du départ avant, 5 Mo après ;
  environ 14 % d'allocations de plus (deux parcours de chaque carte). `python3 scripts/check-docs.py` sans erreur.
- **Commit** : préparation des services calculée un service après l'autre (SCM-34).
