# ADR-0027 — Navigation en espaces : un rail d'espaces et un panneau contextuel, une palette « Aller à »

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-11-30
- **Statut** : accepté
- **Décideur** : Leipa

## Contexte

La barre latérale empilait six sections (Pilotage, Pratiques, Projets, Conformité &
réglementation, Paramétrage, Administration) dans une seule liste de 248 px. Un audit de
la barre (2026-11-30) a mesuré :

- **25 entrées de premier niveau pour un Admin**, environ 1 180 px de liste pour environ
  690 px visibles en 1440 × 900 : l'Administration passait sous le pli, et le style qui
  devait ancrer Paramétrage et Administration au pied (`margin-top: auto`) ne tenait que
  si la liste était plus courte que l'écran ;
- **les trois fonctionnalités mises en avant étaient les moins visibles du menu** : aucune
  entrée pour le tri assisté, la CMDB assistée en quatrième sous-entrée de Configuration,
  visible seulement Configuration ouverte, le serveur MCP réduit à une icône sans libellé
  au pied ;
- « Mes préférences » n'était jamais marquée active ; Paramétrage portait le repère bleu des
  pratiques ; les titres de section n'atteignaient que 3,9:1 de contraste ;
- « Configuration » et « Paramétrage » se côtoyaient, « Amélioration (CSI) » était le seul
  sigle anglais, « NIS 2 » nommait un référentiel alors que le registre accueillera les
  référentiels importés (ADR-0025) ;
- rien n'aidait à aller vite : ni recherche globale, ni création rapide, ni compteur sur
  les files de travail (sas de staging, propositions de la CMDB assistée).

## Décision

1. **Un rail d'espaces de 64 px, toujours visible** : Pilotage, Pratiques, Projets,
   Conformité, **Assistance** (dès qu'une fonctionnalité assistée est activée) et, au pied,
   Réglages, la cloche et le menu du compte. Un espace n'apparaît que s'il a une entrée
   visible pour le rôle (NAV-01).
2. **Un panneau de 216 px montre l'arbre de l'espace affiché**, sous-entrées toujours
   visibles. L'espace affiché est celui de la page ouverte, ou celui choisi dans le rail
   tant qu'il contient la page ouverte ; le panneau se replie (rail seul, choix mémorisé),
   et le rail montre alors les entrées d'un espace dans un menu volant (NAV-02).
3. **Réglages** réunit Mon compte (préférences, jetons d'accès), Paramétrage et
   Administration en sous-groupes (accès, plateforme, traçabilité et données) : « faire » et
   « régler » ne se côtoient plus.
4. **Assistance** réunit les raccourcis du tri assisté, de la CMDB assistée et du serveur
   MCP vers des pages qui existent ailleurs ; ce n'est jamais l'espace de rattachement d'une
   page, et un seul panneau est affiché à la fois : l'état actif reste unique (NAV-07).
5. **Une palette « Aller à » (Ctrl K)** trouve une page du menu, une fiche récente, une
   création permise, et ouvre une fiche par sa référence (NAV-03) ; **« + Nouveau »** ouvre
   le formulaire du registre par son adresse, `?nouveau=1` (NAV-05).
6. **Compteurs des files** (sas de staging, propositions de la CMDB assistée) par un point
   d'API léger, relu au plus une fois par minute (NAV-04) ; **épinglés et récents** gardés
   dans le navigateur (NAV-06).
7. **Libellés** : « Gestion des services IT » au lieu de « Plateforme ITIL », « Amélioration
   continue », « Évaluations » (ex-« NIS 2 »), « Conformité » ; « Configuration » et
   « Paramétrage » sont gardés.
8. Le registre `frontend/src/modules/registry.js` reste la **source unique** : Pilotage y
   entre, avec les espaces, l'Assistance et les créations.

## Conséquences

- Un espace à la fois : passer des pratiques à la conformité coûte un clic sur le rail. En
  contrepartie, la liste ne dépasse plus l'écran, pour aucun rôle.
- La barre ouverte fait 280 px au lieu de 248 ; le rail seul, 64 px comme avant.
- Deux routes nouvelles : `GET /api/console/counters` et `GET /api/links/resolve`.
- Épinglés et récents ne suivent pas l'utilisateur d'un poste à l'autre : ils vivent dans le
  navigateur, comme le repli du menu (confort, pas une donnée).
- Les tests de la coque sont réécrits et `docs/reference/frontend.md` (Navigation cible,
  Design) refait dans la même PR. Les captures de `docs/screenshots` montrent encore
  l'ancienne barre : elles seront refaites après la revue du contenu des pages, qui les
  changera aussi.
- F12 et F13 trouvent leur place sans entrée nouvelle : Évaluations (registre commun),
  Réglages › Paramétrage › Référentiels, onglet « Agents nomades » de Découverte du réseau.

## Alternatives envisagées

- **Remise en ordre des six sections** (sections réservées repliées par défaut,
  Administration en sous-groupes) : la longueur n'est que masquée, Administration dépliée la
  barre refait 1,7 écran, et la mise en avant reste discrète. Écartée.
- **Deux espaces, travail et réglages** (la barre ne porte que le travail, une entrée
  « Réglages » ouvre un menu des réglages) : moins coûteux, mais sans compteurs, épinglés ni
  récents, et les trois fonctionnalités assistées n'y gagnent qu'une pastille. Écartée au
  profit du rail d'espaces, qui en garde le principe (l'espace Réglages).
- **Une section « Fonctionnalités assistées » dans la liste** : vitrine forte, mais elle
  double des entrées dans la même liste et rend l'état actif ambigu. Remplacée par l'espace
  Assistance, affiché seul.
- **Épinglés et récents côté serveur** : ils suivraient l'utilisateur, au prix d'une table,
  d'une API et d'une migration. Écartés pour cette version.
