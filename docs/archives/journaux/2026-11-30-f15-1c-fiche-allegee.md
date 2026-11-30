# 2026-11-30 — F15 étape 1c : fiche allégée, étapes suivantes en boutons

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 1c du chantier F15 (#449), qui clôt l'étape 1. `RecordForm` passe
  l'enregistrement aux conditions d'affichage (`when(form, record)`) et accepte `requiredIn`
  (statuts qui rendent un champ obligatoire). Sur un incident, résolution et code ne paraissent
  qu'au statut Résolu ou Clos, le motif d'attente qu'En attente, le motif de réouverture qu'en
  rouvrant, le motif d'escalade qu'en changeant de responsable. `RecordDetail` offre les étapes
  suivantes en boutons, d'après le graphe des transitions, et annonce les champs à renseigner ;
  replie les règles de la pratique ; compte les liens, commentaires et pièces jointes dans les
  onglets. Au passage, la mise à jour de la fiche (étape 1b) lit les champs saisis par une
  référence et ne s'exécute plus au montage : une frappe juste après l'affichage était écrasée
  (vu une fois sur la CI de #457).
- **Pourquoi** : constats 38 (en partie), 42, 43 et 47 de
  l'[audit du contenu des pages](../audit-contenus-2026-11-30.md) : l'action principale se
  cachait dans une liste, et un incident Nouveau montrait les champs de toutes les étapes.
- **Preuve** : `RecordDetail.allegee.test.jsx` (configuration réelle des incidents : champs
  d'étape absents, bouton « Résolu » qui fait paraître et exige résolution et code, motif de
  réouverture en rouvrant, règles repliées, onglets comptés) ; suite Vitest complète, cinq
  passages stables ; construction de l'interface.
- **Fichiers** : `frontend/src/core/components/RecordDetail.jsx`, `RecordForm.jsx`,
  `frontend/src/modules/incident-management/config.jsx`, `frontend/src/styles.css`
- **Documentation** : `docs/reference/frontend.md` (§ Modules décrits par configuration,
  § Onglets communs des fiches), plan d'action (étape 1 faite)
- **Commit** : F15 étape 1c
