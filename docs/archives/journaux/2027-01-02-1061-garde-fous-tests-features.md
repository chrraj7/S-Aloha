# 2027-01-02 — Garde-fous : le projet des tests de features est de l'outillage (#1061)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `scripts/garde-fous.py` range dans `OUTILLAGE` `tests/*.Features.Tests/*.csproj`, à côté de
  `tests/*.Api.Tests/*.csproj`. Une PR qui change le projet des tests du conteneur `features` demande désormais
  l'étiquette `outillage` et est classée `risque-sensible`, comme pour le projet des tests de l'API.
- **Pourquoi** : #1061 — ce projet est joué par la CI (`ci.yml`, couverture comprise) au même titre que celui de
  l'API. Le contrôle des tests ne compte tests et assertions que dans les fichiers `.cs` modifiés : un projet qui
  retire ses sources de la compilation n'en modifie aucun, et passait `risque-code` sans garde-fou franchi.
- **Fichiers** : `scripts/garde-fous.py` (outillage : la PR attend l'accord du mainteneur). Le contrôle est étendu,
  aucun n'est affaibli.
- **Documentation** : aucune référence à changer — `architecture.md`, paragraphe de Garde-fous, parle de la
  « configuration des tests » sans lister les projets.
- **Vérifié** : dans une copie du dépôt, un commit qui ajoute `<Compile Remove="*.cs" />` au projet
  `tests/Tafarina.Features.Tests/Tafarina.Features.Tests.csproj`, puis `garde-fous.py <base> HEAD`. Script de
  `main` : `risque-code`, « aucun garde-fou franchi ». Script corrigé : `risque-sensible`, « 1 garde-fou(s)
  franchi(s) », et « aucun garde-fou franchi » avec `--etiquettes outillage`. Un fichier `.cs` de ce projet reste
  `risque-code`, le projet des tests de l'API reste outillage.
- **Commit** : correction de #1061.
