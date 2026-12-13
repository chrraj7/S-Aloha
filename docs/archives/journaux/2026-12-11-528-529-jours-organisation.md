# 2026-12-11 — Jour de l'organisation : respect des délais des demandes et relances datées (#528, #529)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : deux restes du passage à l'heure de l'organisation (F16).
  - **#528, REQ-41** : le taux de respect des délais comparait l'instant de satisfaction à l'échéance ;
    une échéance saisie, rangée à minuit UTC, faisait compter « en retard » une demande satisfaite ce
    jour-là. Une échéance saisie est désormais tenue jusqu'à la fin de son jour pour l'organisation ;
    une échéance calculée reste un instant.
  - **#529, SOC-21** : quatre relances datées écrivaient la date UTC d'un instant (mise en œuvre d'un
    changement, dernière activité d'un problème, dernière vérification d'un CI, échéance calculée
    d'une demande) ; elles donnent la date de l'organisation (ORG-13). Les dates du calendrier ne
    changent pas.
- **À savoir** : le libellé d'une relance sert aussi à ne la notifier qu'une fois ; un événement dont
  la date affichée change avec ce correctif peut être notifié une seconde fois après la mise à niveau.
- **Vérifié** : deux tests d'API ajoutés (une demande due le jour de sa satisfaction et une due la
  veille ; un changement prévu à 20:00 UTC avec l'organisation à Nouméa), qui échouent sur le code
  d'avant ; classes voisines au vert (32 tests).
- **Documentation** : `docs/reference/practices/service-request-management.md` (REQ-41),
  `docs/reference/reporting.md` (REP-60), `docs/reference/business-rules.md` (SOC-21)
- **Commit** : #528, #529
