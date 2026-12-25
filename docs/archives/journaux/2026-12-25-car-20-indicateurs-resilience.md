# 2026-12-25 — Résilience : les indicateurs de l'onglet Configuration lisent la CMDB une fois (CAR-20, CAR-14)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les indicateurs de la résilience du reporting (onglet Configuration, CAR-20) lisent le graphe, les CI et
  les procédures une fois pour tous les services, au lieu de les relire pour chaque service ; chaque carte de service se
  calcule puis se lâche. Le nombre de composants critiques (CAR-14) s'y compte par deux parcours partagés, l'un depuis
  les CI des services Élevés, l'autre depuis les applications Vitales, sans liste de noms. La liste des composants
  critiques garde son contenu ; le nom de chaque application Vitale n'y est plus construit qu'une fois.
- **Pourquoi** : sur une grande CMDB, l'onglet relisait la CMDB service par service et parcourait l'amont de chaque
  application Vitale une à une, en gardant un nom par couple (application, CI) : durée et mémoire croissaient bien plus
  vite que la CMDB.
- **Vérifié** : test d'API
  `ResilienceTests.CAR_20_les_indicateurs_de_l_onglet_lisent_la_CMDB_une_fois_pour_tous_les_services`, rouge avant la
  correction (27 commandes SQL, 226 avec vingt services de plus), vert après, avec le décompte de l'onglet égal à la
  liste des composants critiques ; mesure jetable sur 6 000 CI et 150 services : mêmes indicateurs, 1,1 à 1,5 s et
  environ 160 Mo alloués par appel, contre 3,4 à 6,3 s et environ 980 Mo avant ; `python3 scripts/check-docs.py` sans
  erreur.
- **Commit** : indicateurs de la résilience de l'onglet Configuration (CAR-20).
