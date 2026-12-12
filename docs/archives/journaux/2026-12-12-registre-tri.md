# 2026-12-12 — Registres : l'ordre est écrit, les en-têtes se trient

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. API : la liste d'une pratique accepte `sort` (`RecordController.Order`) — `reference`,
     `status` (rang dans le cycle de vie, calculé par la base), et une clé de la pratique par
     `SortBy` : `priority` (incidents, problèmes), `dueDate` (demandes, améliorations, les
     enregistrements sans échéance en dernier) ; préfixe `-` pour l'ordre décroissant ; sans
     `sort`, ou avec une clé inconnue, l'ordre d'avant (du plus récent au plus ancien) ;
  2. interface : le registre commun écrit son ordre sous la barre de filtres ; les en-têtes
     triables sont des boutons (croissant, décroissant, retour à l'ordre par défaut), l'état
     est annoncé par `aria-sort` et le tri vit dans l'adresse, comme les filtres.
- **Pourquoi** : audit de design du 2026-12-11, lot 6 (A25), sur décision du mainteneur du
  2026-12-12 (#591). La première page d'un registre ne disait pas ce qu'elle montrait, et ses
  en-têtes étaient inertes.
- **Non changé** : les enregistrements clos ne sont pas masqués par défaut (même décision) ;
  sur téléphone, où les lignes sont des cartes sans en-tête, l'ordre est écrit mais ne se
  change pas.
