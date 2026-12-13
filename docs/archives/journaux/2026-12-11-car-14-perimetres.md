# 2026-12-11 — Critical components: the affected applications follow the perimeters (CAR-14, CAR-08)

<sub>[← Archives](../readme.md)</sub>

- **What**: `GET /api/configuration-items/critical` names each Vital application affected by a critical
  component according to the user's perimeters, like the other outputs of resilience (`Resilience.Name`):
  its reference and its title if they can see it, “CI in another perimeter” otherwise. It still counts in the computation:
  the component stays critical and its highest criticality stays “Vital” (CAR-08). Two masked applications
  give two entries, so that the “Affects” list keeps the right count.
- **Why**: CAR-14 reads “in the user's perimeters”, and CAR-08 wants a CI of another perimeter
  without a reference, title or link.
- **Test**: `ResilienceTests.CAR_14_une_application_Vitale_d_un_autre_perimetre_figure_sans_etre_nommee`.
- **Documentation**: no rule changes (CAR-08 and CAR-14 already describe this behaviour).
- **Commit**: CAR-14, perimeters of the affected applications
