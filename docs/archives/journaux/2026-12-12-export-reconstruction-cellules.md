# 2026-12-12 — Plan de reconstruction : l'export met chaque valeur de l'en-tête dans sa cellule

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans l'export CSV du plan de reconstruction d'un service (CAR-16, CAR-18), la référence et le titre du
  service, puis la liste des CI d'un cycle, sont chacun un champ entier, comme les lignes du tableau. Les deux
  premières lignes deviennent « Plan de reconstruction;référence;titre » et « Cycle de dépendances, aucun
  ordre;liste ». Avant, ces valeurs étaient insérées au milieu d'un texte : un titre contenant « ; » était coupé en
  plusieurs cellules par le tableur.
- **Pourquoi** : une valeur protégée par `Cell()` ne reste une cellule de texte que si elle occupe un champ entier
  (même règle que l'export du journal d'audit, ADM-31).
- **Test** : `ResilienceTests.CAR_16_l_export_met_chaque_valeur_de_l_en_tete_dans_sa_cellule` — un CI dont le titre
  porte des points-virgules, pris dans un cycle ; l'export relu comme un tableur a trois cellules en première ligne,
  deux sur la ligne du cycle, et aucune cellule ne commence par `=`, `+` ou `@`.
- **Documentation** : note du journal des versions.
- **Commit** : export du plan de reconstruction, cellules de l'en-tête
