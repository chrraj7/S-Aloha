# 2027-01-01 — Modifications simultanées d'une fiche et requalification en double (#933)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le détail et la modification du socle (`RecordController`) rendent la version de la ligne en `ETag`
  (`xmin` de PostgreSQL, qui change à chaque écriture, sans colonne ni migration). Une modification qui porte
  `If-Match` verrouille la ligne (`FOR UPDATE`, dans une transaction) et est refusée en 409 si la version n'est plus
  celle de la base ; « * » ou pas d'en-tête : comme avant ; en-tête illisible : 400. Le refus vient après les
  contrôles de visibilité et de droit : un compte qui ne voit pas la fiche reçoit toujours 404. L'interface
  (`api.js`, `records(path)`) garde la version lue et la renvoie à chaque `update` et `applyProposal` ; une écriture
  par une route de la fiche l'oublie. La requalification (`POST /api/requests/{id}/requalify`) verrouille la ligne de
  la demande jusqu'à l'enregistrement, comme la décision du CAB : le second envoi lit la demande annulée et est refusé.
- **Pourquoi** : #933 — deux modifications simultanées, la dernière effaçait l'autre ; quatre requalifications
  simultanées créaient quatre changements. Décision du mainteneur du 2026-12-31 (option B) : jeton facultatif,
  vérifié quand le client l'envoie ; le client mobile et l'outil MCP y passeront dans des PR à part, et l'exiger de
  tous se décidera alors.
- **Fichiers** : `RecordController.cs`, `ServiceRequestsController.cs`, `api.js`, les tests.
- **Documentation** : `architecture.md` (`RecordController`), `frontend.md` § Session côté navigateur, REQ-12
  (`gestion-des-demandes.md`, cellule de statut).
- **Vérifié** : `ConcurrencyTests` — deux comptes lisent la même version d'un incident ; le premier modifie la
  description, le second change l'impact sur l'ancienne version : 409, la description reste ; relue, la fiche se
  modifie ; la version rendue par la modification est celle qu'une lecture rend ; « * » et l'absence d'en-tête
  passent, un en-tête illisible est refusé. Quatre requalifications simultanées : une seule aboutit, un seul lien
  vers un changement. Rouges sur `main` 7078f42 (pas d'`ETag` ; quatre requalifications abouties), verts avec le
  changement. Témoin : un compte d'un autre périmètre reçoit 404 avec une version quelconque. `api.test.js` : la
  version lue repart en `If-Match`, celle de la réponse la remplace, une action sur la fiche l'oublie.
- **Commit** : correction de #933.
