# 2026-12-12 — API : le test ORG-13 ne sort plus de la fenêtre de la relance CHG-24

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le test `DatedEventsTests.ORG_13_la_date_d_un_instant_est_celle_de_l_organisation` (#529) place un
  changement le soir en UTC pour vérifier que la relance « Mise en œuvre le … » porte la date de Nouméa (UTC+11), le
  lendemain. Il prenait 20:00 UTC aujourd'hui, ou le lendemain 20:00 passé 19:55. La relance CHG-24 ne regarde que les
  débuts des 24 h à venir : entre 19:55 et 20:00 UTC, le lendemain 20:00 tombait 24 h à 24 h 05 plus tard, hors de la
  fenêtre, et le test échouait. Passé 19:55, il prend désormais 13:30 UTC le lendemain (00:30 à Nouméa), de 13 h 30 à
  17 h 35 plus tard : dans la fenêtre, et toujours un autre jour à Nouméa qu'en UTC.
- **Pourquoi** : la CI de #657 a échoué sur ce seul test (job « API (.NET) » de 19:53 à 19:55 UTC), alors que #657 ne
  touche pas à l'API ; il échouait de même, cinq minutes par jour, sur toute PR et sur `main`.
- **Test** : le calcul de l'ancien et du nouveau début rejoué pour chaque quart de minute d'une journée, avec deux
  minutes de marge pour la relance : l'ancien sort des conditions de 19:55:00 à 19:59:45, le nouveau à aucun instant
  (début dans les 24 h, au moins 5 minutes d'avance, jour de Nouméa différent du jour UTC). Le test vérifie toujours
  la même chose. L'application ne change pas.
- **Documentation** : aucune, le comportement de l'application ne change pas.
- **Commit** : test ORG-13, fenêtre de la relance CHG-24
