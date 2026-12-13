# 2026-12-05 — Décisions en suspens : F12 abandonné pour un NIS 2 configurable, agent d'inventaire sur le réseau de l'organisation

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les deux chantiers spécifiés le 2026-11-24 et en attente de décision sont tranchés
  par le mainteneur.
  - **F12 abandonné** : ADR-0025 rejeté, REF-01 à REF-15 retirées (le document reste pour
    l'historique). À la place, le **référentiel NIS 2 configurable**
    ([ADR-0028](../../decisions/adr-0028-configurable-nis2-framework.md), accepté) : la
    structure embarquée reste le défaut ; l'Admin importe une structure complète en CSV ou
    XLSX, qui la remplace comme version en vigueur (NIS-26) ; chaque exigence peut porter un
    niveau, réglé dans l'application ou par l'import (NIS-27) ; la maturité se calcule alors
    par niveaux, 3 exigé à chaque palier (NIS-28) ; NIS-22 complétée (l'alignement au
    démarrage ne touche plus une structure importée). ADR-0012 : points 3 et 4 complétés.
  - **F13 phase 4** : [ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)
    accepté, sur le réseau de l'organisation seulement (sur site ou par son VPN) : aucune
    exposition hors du réseau, aucune signature de code ; .NET, aucune donnée d'utilisateur,
    24 heures par défaut, pas de mise à jour automatique, provenance et SHA-256, Windows x64
    et Linux x64 confirmés. CFG-63 et la route de l'agent le disent ; « agent nomade » devient
    « agent d'inventaire » dans la référence, le README et la page Soutenir.
- **Pourquoi** : la conformité reste centrée sur NIS 2, que l'organisation doit pouvoir suivre
  ou adapter sans attendre une version de S-Aloha, avec une maturité qui prouve chaque palier
  au lieu d'une moyenne. L'agent ne justifie ni une exposition de l'API sur Internet ni une
  signature au nom du projet.
- **Suite** : NIS-26 à NIS-28 et CFG-58 à CFG-64, NIS-25 sont prêtes à implémenter (lot 3).
  [#478](https://github.com/chrraj7/S-Aloha/issues/478) ne dépend plus de F12 : la page garde
  le titre « Référentiel NIS 2 ».
- **Documentation** : `docs/decisions/` (ADR-0012, ADR-0025, ADR-0026, ADR-0028, index),
  `docs/reference/practices/nis2-compliance.md`, `imported-framework-assessments.md`,
  `service-configuration-management.md`, `practices/readme.md` (synthèse : 445 ✅, 11 🔜),
  `docs/reference/business-rules.md`, `docs/reference/frontend.md`, `docs/action-plan.md`,
  `README.md`, `docs/sponsoring.md`
- **Commit** : décisions F12 et F13 phase 4
