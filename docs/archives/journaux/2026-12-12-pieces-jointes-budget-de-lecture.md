# 2026-12-12 — Pièces jointes : le plafond de lecture du XML vaut pour le fichier entier

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'extraction du texte d'une pièce jointe Office Open XML (docx, xlsx, pptx) décompte la lecture de
  toutes ses parties d'un même budget de 20 millions (RAG-12 : « 20 millions de caractères au plus par document »).
  Budget épuisé, la lecture s'arrête et le texte déjà extrait est gardé. Avant, le plafond valait pour chaque partie
  de l'archive, jusqu'à 500 parties.
- **Pourquoi** : la règle borne le coût d'un fichier déposé, pas celui de chacune de ses diapositives ou feuilles ;
  l'indexation d'un enregistrement relit ses pièces jointes à chaque passage.
- **Test** : `AttachmentTextBudgetTests`, sans base ni API —
  `RAG_12_le_plafond_de_lecture_vaut_pour_le_fichier_entier` (six diapositives de 6 millions de caractères : les
  trois premières sont lues, la quatrième est coupée) et `RAG_12_une_presentation_ordinaire_est_lue_en_entier`
  (douze diapositives, texte et ordre inchangés).
- **Documentation** : note du journal des versions ; l'énoncé de RAG-12 ne change pas.
- **Commit** : pièces jointes, budget de lecture par fichier
