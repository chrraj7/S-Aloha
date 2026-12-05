# ADR-0028 — Référentiel NIS 2 configurable : structure importable en CSV ou XLSX, niveaux par exigence, maturité par niveaux

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-05
- **Statut** : accepté
- **Décideur** : Leipa

## Contexte

La pratique [Conformité NIS 2](../reference/processus/conformite-nis2.md) évalue un
périmètre sur le ReCyF de l'ANSSI. Sa **structure** (objectifs, piliers, exigences,
thématiques, cibles, numéros des mesures ISO) est embarquée dans l'API et alignée à chaque
démarrage ; seul son **texte** s'importe
([ADR-0012](adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md)). Deux limites
en découlent :

- **Le référentiel suit le rythme des versions de S-Aloha.** Le ReCyF est une « version de
  travail » : une nouvelle version de l'ANSSI, ou une adaptation propre à l'organisation
  (exigences ajoutées, reformulées, cibles revues), attend une version du logiciel.
- **La maturité se déduit d'un score moyen** (seuils de 25 à 90 %,
  [NIS-12](../reference/processus/conformite-nis2.md#6-délais-calculs-et-alertes)). Une
  moyenne élevée ne prouve pas qu'un palier est tenu : les modèles de maturité exigent
  toutes les pratiques d'un niveau, et celles des niveaux inférieurs.

Le chantier F12 proposait d'évaluer d'autres référentiels importés à côté de NIS 2
([ADR-0025](adr-0025-referentiels-de-conformite-importes.md)). Le mainteneur l'a écarté le
2026-12-05 : la conformité reste centrée sur NIS 2, rendu configurable.

## Décision

1. **La structure embarquée reste le référentiel par défaut** : une installation neuve
   évalue sur le ReCyF sans rien importer, comme aujourd'hui.
2. **L'Admin importe une structure complète** (objectifs, piliers, exigences, thématiques,
   cibles, mesures ISO, texte et niveaux s'il y en a), en **CSV ou XLSX**. La structure
   importée devient la **version en vigueur** ; l'alignement au démarrage ne la modifie plus,
   et signale seulement une version embarquée plus récente. L'Admin exporte la structure en
   vigueur pour la modifier et la réimporter, et peut revenir à la structure embarquée.
3. **Chaque exigence peut porter un niveau** (2 à 5, l'échelle de maturité existante),
   réglé par l'Admin dans l'application, exigence par exigence, ou par l'import.
4. **La maturité se calcule par niveaux** quand toutes les exigences applicables en ont un :
   le plus haut niveau dont toutes les exigences applicables, et celles des niveaux
   inférieurs, sont notées au maximum (3). Sinon, les seuils de NIS-12 restent la règle.
5. **Les évaluations gardent leurs règles** : une évaluation validée reste figée sur ses
   exigences, niveaux compris ; la rouvrir la réaligne sur la version en vigueur
   ([NIS-18](../reference/processus/conformite-nis2.md#5-règles-de-gestion)).

La spécification est dans [conformité NIS 2](../reference/processus/conformite-nis2.md#5-règles-de-gestion)
(NIS-22 complétée, NIS-26 à NIS-28).

## Conséquences

- Rien de neuf n'entre dans le dépôt : la structure embarquée reste celle d'ADR-0012, et une
  structure importée, texte compris, l'est sous la responsabilité de l'organisation, comme le
  texte aujourd'hui.
- Le classeur XLSX se lit sans bibliothèque nouvelle, comme l'indexation des pièces jointes
  lit déjà l'Office Open XML ([RAG-12](../reference/recherche.md)) : première feuille,
  chaînes partagées, cellules texte et nombre.
- Le ReCyF ne définit aucun niveau : la structure embarquée n'en porte pas, et sa maturité
  reste calculée par seuils tant que l'Admin n'en a pas réglé.
- Les piliers (quatre) et les cibles (« EI/EE », « EE ») restent fixes : le filtre par
  catégorie d'entité (NIS-01), les scores par pilier et le reporting en dépendent.
- L'issue des libellés NIS 2 ([#478](https://github.com/chrraj7/S-Aloha/issues/478)) ne
  dépend plus d'un renommage en « Référentiels » : la page garde son titre.

## Alternatives envisagées

- **Référentiels importés à côté de NIS 2** (F12, [ADR-0025](adr-0025-referentiels-de-conformite-importes.md))
  — écarté par le mainteneur le 2026-12-05 au profit d'un NIS 2 configurable : un seul
  modèle d'évaluation, sans échelle libre ni association de colonnes à l'import.
- **Import seul, sans structure embarquée** — écarté : une installation neuve n'aurait aucun
  référentiel avant l'import.
- **Niveaux par la seule colonne de l'import** — écarté : l'Admin doit pouvoir les régler et
  les corriger dans l'application, sans repasser par un tableur.
- **CSV seul** — écarté : les organisations tiennent leurs référentiels en classeur, et la
  lecture de l'XLSX existe déjà dans le code.
