# 2026-12-07 — Spécifie la rédaction assistée (F17) : RED-01 à RED-14, ADR-0030 proposé

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : spécification d'une quatrième fonctionnalité assistée, la **rédaction assistée**
  ([document de référence](../../reference/redaction-assistee.md), 14 règles RED en lot 3,
  [ADR-0030](../../decisions/adr-0030-redaction-assistee.md) proposé, chantier
  [F17](../../plan-action.md#rédaction-assistée-f17)). À la demande d'un utilisateur, un modèle de
  langage prépare le brouillon d'un article de connaissance tiré d'un incident résolu, ou de la
  revue d'un incident majeur dans la description du problème relié. Le brouillon est une
  proposition : son demandeur seul le voit, le relit côte à côte avec ses sources, le modifie,
  l'accepte ou l'écarte, et reste l'auteur ; références, dates, heures et nombres sont vérifiés
  dans les sources ; mesure et calibrage comme la CMDB assistée.
- **Pourquoi** : l'article et la revue sont le texte qu'un centre de services n'écrit pas, et qui
  manque ensuite à la recherche et au tri assisté. Un assistant de discussion intégré à la console a
  été étudié et écarté le même jour : texte impossible à valider, conversations à conserver,
  aucune mesure ; la discussion libre passe par le serveur MCP.
- **Revue du mainteneur** (le même soir, « ok pour les recommandations ») : brouillon visible et
  décidé par son seul demandeur (ses périmètres ont borné les sources) ; jamais recalculé, même
  quand la fiche change, la clôture automatique d'un incident comprise ; dates et heures écrites
  `JJ/MM/AAAA HH:mm`, heure de l'organisation, pour que le contrôle se calcule ; notes de travail
  gardées et signalées ; limite de demandes par heure en réglage de l'Admin ; relecture dans un
  cadre à la hauteur de l'écran ; amendements d'OPT-14, OPT-15 et OPT-28. Une demande passe avant
  une analyse de fond ; la revue s'ajoute sous un intertitre quand la description est remplie ;
  la règle des nombres se mesure au calibrage ; brouillons en français. Une entrée « Incidents
  résolus sans article » dans l'espace Assistance, suggérée, n'est pas retenue.
- **Documentation** : `docs/reference/redaction-assistee.md`, `docs/decisions/adr-0030-redaction-assistee.md`
  et l'index des décisions, `fonctionnalites-optionnelles.md` (§ 1, OPT-03, OPT-08, OPT-14,
  OPT-15, OPT-28), `processus/gestion-des-connaissances.md` (KB-12, KB-16),
  `processus/gestion-des-incidents.md` (INC-19), `processus/gestion-des-problemes.md` (PRB-22),
  `reporting.md` (REP-70), `securite.md`, `frontend.md`, `glossaire.md`, `processus/readme.md`
  (synthèse : 472 ✅, 14 🔜), `docs/readme.md` (l'organisation n'est plus « à venir »),
  `docs/plan-action.md` (§ F17 ; la ligne d'après 1b soldée : issue S-Aloha Mobile#8 ouverte)
- **Suite** : le code, en cinq étapes, après le lancement (après le 2027-01-26).
- **Commit** : spécification de la rédaction assistée (RED-01 à RED-14, ADR-0030)
