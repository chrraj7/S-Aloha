# 2026-12-12 — Fiches : retard d'une action dans le problème, libellés visibles

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. dans la fiche d'un problème, une action corrective en retard porte son échéance en rouge et
     le badge « en retard » ; le calcul est celui de la liste des actions (une seule fonction,
     `overdue`, exportée par `Actions.jsx`) ; la liste de statut d'une action a un nom lu par les
     lecteurs d'écran ;
  2. « Référence de l'incident parent » (encadré « Même panne »), « Requalifier en » et « Motif de
     la requalification » (encadré « Besoin non standard ») ont un libellé écrit au-dessus du
     champ ; les exemples commencent par « Ex. : » pour ne pas se lire comme une valeur saisie.
- **Pourquoi** : audit de design du 2026-12-11 (A34, A36). Le retard d'une action se lisait dans
  `/actions` et pas dans la fiche du problème qui la porte ; un champ sans libellé visible
  n'avait que son exemple, « INC-2026-0042 », qui ressemblait à une référence déjà saisie.
- **Vérifié** sur le laboratoire : deux actions en retard signalées dans la fiche de leur
  problème ; libellés visibles sur un incident et une demande ; aucune erreur de page.
- Fin du lot 4 de l'audit.
