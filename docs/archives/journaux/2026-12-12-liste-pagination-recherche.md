# 2026-12-12 — Listes : pagination commune, deux recherches distinguées, barre de filtres sur téléphone

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `core/components/Pager.jsx` : la pagination des registres devient un composant, repris par le
     sas de staging et par le journal d'audit (qui écrivait « Précédente · Page 1 sur 2 ·
     Suivante ») ; les nombres s'écrivent à la française ;
  2. Connaissances : « Chercher d'abord » a un champ libellé « Décrivez le symptôme » et un bouton
     « Chercher » ; le champ du registre, dessous, s'appelle « Filtrer les articles », bouton
     « Filtrer » (`searchLabel`, `searchSubmit` de la configuration d'un registre) ;
  3. à 640 px et moins, la barre de filtres d'un registre est une grille : la recherche et son
     bouton sur une ligne, chaque filtre sur toute la largeur, sous son libellé.
- **Pourquoi** : audit de design du 2026-12-11, lot 6 (A21 pour la pagination, A32, A33). Deux
  boutons « Rechercher » se suivaient sur la page des connaissances sans dire ce qui les
  distingue ; à 390 px le libellé « Statut » flottait loin de sa liste.
- **Reste du lot 6** : les barres de filtres à textes d'invite seuls (utilisateurs, journal
  d'audit, inventaire, cartographie, historique) à libeller ; l'ordre d'un registre à écrire et le
  tri par en-tête (A25), qui demande un paramètre de l'API.
