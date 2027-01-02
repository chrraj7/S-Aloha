# 2027-01-02 — Continuité : l'organisateur d'un exercice prévu n'est plus accepté sans l'annuaire (SCM-02)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `ContinuityExercisesController.ValidateAsync` : quand l'annuaire ne répond pas, la désignation d'un autre organisateur
    est refusée en 503 pour un exercice prévu ; elle reste acceptée et tracée au journal de l'API pour une activation
    réelle (SCM-16), comme le responsable d'un incident majeur (INC-13).
  - `RecordController` : `ValidationStatus`, le statut du refus de `ValidateAsync` (400 par défaut), pour rendre ce 503.
- **Pourquoi** : SCM-02, décision du mainteneur du 2027-01-02 (énoncé complété). L'organisateur reçoit le droit de
  modifier la fiche : un compte dont le rôle n'a pas pu être vérifié ne le reçoit plus pour un exercice qui peut
  attendre ; une activation réelle, elle, n'attend pas.
- **Vérifié** : `ContinuityExercisesTests.SCM_02_annuaire_injoignable_un_exercice_prevu_refuse_l_organisateur_une_activation_reelle_l_accepte`,
  rouge sur `main` (201 au lieu de 503), vert sur la branche.
- **Commit** : SCM-02, organisateur d'un exercice prévu refusé quand l'annuaire est injoignable.
