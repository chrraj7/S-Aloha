# 2026-12-12 — Dette de style, première passe : alias, tailles, identifiants, plafond

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. les alias historiques (`--muted`, `--danger`, `--line` : 43 usages ; `--ink`, `--blue`,
     `--blue-soft`, `--ok`, `--warn` : aucun) sont remplacés par le jeton qu'ils désignaient,
     puis retirés de `:root` ;
  2. les 26 `fontSize: 13` en ligne deviennent `var(--fs-sm)` (13 px : même rendu) ;
  3. les identifiants fixes de six composants (modèles de changement, catalogue des demandes,
     sas, préférences, boîte de confirmation, boîtes d'étape et de périmètre) viennent de
     `useId` ;
  4. préférences : l'aide de chaque mode de courriel n'est plus un `<small>` dans un bloc déjà
     réduit (10,8 px), mais un texte d'aide à la taille commune ;
  5. `core/coherence.f15.test.js` refuse le retour des alias et des tailles en pixels, et
     plafonne les styles en ligne : 400 au total (389 mesurés), 25 par fichier.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27, A55) : trois règles écrites
  (jetons, alias, `useId`) n'étaient pas tenues par le code ancien.
- **Limite de cette passe** : seuls des remplacements au rendu identique ont été faits. Le
  passage des styles en ligne à des classes (fiche d'un problème, découverte, fiche d'un CI,
  référentiel, questionnaire, actif du sas) demande de comparer des captures avant et après :
  il viendra par passes, en abaissant le plafond à chaque fois.
