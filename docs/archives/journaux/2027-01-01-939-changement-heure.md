# 2027-01-01 — Changement d'heure : calendrier de service et courbes du reporting (SLM-14, ORG-12)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `ServiceCalendar` lit toujours les plages d'un jour en heure locale, mais mesure les durées (`Add`,
  `Between`) entre instants UTC ; le tableau de bord avance de jour en jour dans le calendrier de l'organisation
  (volumétrie de la synthèse, burn-up des incidents, découverte de la configuration), et non plus de 24 h en 24 h
  depuis minuit.
- **Pourquoi** : la nuit d'un changement d'heure, l'échéance d'un P1 de 4 h d'un service 24 h/24 avec férié tombait
  une heure trop tôt (été) ou trop tard (hiver), et une période qui traverse le changement perdait son dernier jour
  (#939).
- **Fichiers** : `ServiceCalendar.cs`, `DashboardController.cs`, `ServiceCalendarTests.cs`, `DashboardTests.cs`.
- **Documentation** : SLM-14 et ORG-12 (cellules de statut).
- **Vérifié** : `SLM_14_une_duree_de_service_se_mesure_en_UTC_aux_deux_changements_d_heure` (28/03/2027 et
  25/10/2026, `Add` et `Between`) et `ORG_12_les_courbes_comptent_chaque_jour_de_la_periode_au_changement_d_heure`
  (15/03 au 05/04/2026 : 22 points), rouges sur `main` (02:30 au lieu de 03:30 ; 21 points), verts ensuite.
- **Commit** : correction de #939.
