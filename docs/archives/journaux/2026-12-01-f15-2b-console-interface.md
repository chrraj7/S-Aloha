# 2026-12-01 — F15 étape 2b : console à cinq lignes, relances en tableau, gestes de départ

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 2b du chantier F15 (#450), qui clôt l'étape 2. La console demande cinq lignes
  par liste (`limit=5`, étape 2a) ; l'en-tête d'une liste et les tuiles comptent les totaux,
  « Voir les N » recharge la console entière. Nouvelles listes « Pannes probables » (Urgent) et
  « CMDB assistée : propositions à décider » (Décisions, par tâche), marquées « Assisté ». Les
  douze motifs de relance tiennent en un tableau (nombre, les plus anciens), chaque ligne
  dépliant sa liste ; les relances personnelles passent dans « Mon travail » sous un intertitre,
  au ton du groupe. La console vide propose les gestes de départ ; la date se calcule à
  l'affichage ; « évaluations à renouveler » sans « NIS 2 ».
- **Pourquoi** : constats 1 à 6 de l'[audit du contenu des pages](../audit-contenus-2026-11-30.md).
- **Preuve** : `Console.f15.test.jsx` (cinq lignes demandées, totaux dans les tuiles et le
  tableau, « Voir les 214 » qui recharge tout ; pannes et propositions marquées ; gestes de
  départ ; date du jour) ; `Console.test.jsx` adapté (les lignes des relances se déplient, mêmes
  assertions) ; suite Vitest complète et construction de l'interface vertes.
- **Fichiers** : `frontend/src/core/pages/Console.jsx`, `frontend/src/api.js`,
  `frontend/src/styles.css`
- **Documentation** : `docs/reference/frontend.md` (§ Design, Console), plan d'action (étape 2)
- **Commit** : F15 étape 2b
