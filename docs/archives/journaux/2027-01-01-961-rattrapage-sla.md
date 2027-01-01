# 2027-01-01 — Rattrapage des échéances SLA : seuls les services sous SLA, seules les échéances posées (#961)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `IncidentSla.BackfillAsync` ne lit que les incidents dont le service a un SLA En vigueur. Il compte les
  incidents qui ont reçu une échéance de résolution ou de prise en charge, et non plus les incidents relus.
- **Pourquoi** : #961. Les incidents d'un service sans SLA restaient sans échéance : ils étaient repris, avec deux
  calculs chacun, à chaque démarrage. Le journal les annonçait comme rattrapés, par exemple « 6140 incident(s) » à
  huit démarrages de suite.
- **Reste** : les SLA ne sont pas encore chargés une fois pour toutes. Chaque incident encore à rattraper refait ses
  requêtes. Ne restent à rattraper que les incidents d'un service sous SLA, ceux qui peuvent recevoir une échéance.
- **Documentation** : `exploitation.md`, paragraphe du rattrapage au démarrage.
- **Vérifié** : `SlaBackfillTests.INC_21_le_rattrapage_ne_reprend_pas_les_incidents_sans_SLA_et_compte_les_echeances_posees`.
  Le test crée un incident sur un service sans SLA, et un autre sur un service sous SLA dont l'échéance est effacée.
  Le premier rattrapage pose cette échéance, le suivant renvoie 0. Rouge sur `main` (2 au second rattrapage), vert
  avec le changement. Tests d'incidents, de SLA et du tableau de bord verts.
- **Commit** : correction de #961.
