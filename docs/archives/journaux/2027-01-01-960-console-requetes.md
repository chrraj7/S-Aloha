# 2027-01-01 — Console : les appuis des services lus une fois (#960)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `Resilience.DueAsync` (tests de restauration à refaire, CAR-17, lus par la console) et
  `Resilience.ServicesByCiAsync` (composants critiques, CAR-14) lisent une fois les CI retirés et les CI qui appuient
  tous les services, puis calculent la carte de chaque service par la variante sans lecture
  (`CmdbMap.UpstreamOfService`, déjà employée par la continuité des services depuis #565). Avant, chaque service
  faisait deux lectures de plus (`CmdbMap.UpstreamOfServiceAsync`).
- **Pourquoi** : #960 — `GET /api/console?limit=5` envoyait 223 requêtes SQL et lisait 133 357 lignes sur le volume
  de la revue de performance, dont deux requêtes par service.
- **Fichiers** : `Resilience.cs`, un test.
- **Documentation** : `cartographie-et-resilience.md`, cellules de statut de CAR-14 et CAR-17.
- **Vérifié** : `ResilienceTests.CAR_14_CAR_17_la_console_et_les_composants_critiques_lisent_les_appuis_une_fois_pour_tous_les_services`
  — vingt services de plus ne font pas vingt requêtes de plus, ni à la console ni aux composants critiques, et
  l'application appuie toujours les vingt et un services. Rouge sur `main` c6018f3 (console : 88 commandes SQL
  avant, 127 avec vingt services de plus), vert avec le changement. Les autres tests de la résilience, de la
  cartographie et de la console, verts sans changement.
- **Commit** : correction de #960.
