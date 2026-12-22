# 2026-12-22 — Continuité des services (F20) : confirmer la fin d'une opération et la clôture

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : « Terminer l'opération » (SCM-17) et « Clore l'exercice » (SCM-08) agissaient au premier
  clic, alors que « Démarrer l'opération » demande une confirmation. Les deux gestes ne se défont
  pas : la fin fixe la date, la durée et les mesures de la réalisation, la clôture fige l'exercice.
  Chacun ouvre désormais la boîte de confirmation commune (`confirmAction`), qui dit ce qu'il fixe ;
  « Annuler » ne fait rien partir.
- **Pourquoi** : relevé en passant les pages au clavier dans un navigateur, sur une pile de `main`
  (`999230f6`). Décision du mainteneur du 2026-12-22 : « ajoute une confirmation avant de terminer
  l'opération et de clore ».
- **Limite** : l'interface seule change ; l'API accepte toujours `POST …/finish` et `POST …/closure`
  sans autre précaution. « Enregistrer la réalisation », pour un exercice mené sans conduite, ne
  demande pas de confirmation : la décision ne le vise pas.
- **Tests** : `ExerciseConduct.test.jsx` et `ExerciseTabs.test.jsx` — annulée, la demande ne part
  pas ; confirmée, elle part.
- **Documentation** : `docs/reference/processus/gestion-de-la-continuite-des-services.md` (SCM-08,
  SCM-17), `changelog.d/f20-confirmation-fin-cloture.md`
- **Commit** : F20, confirmation de la fin d'une opération et de la clôture
