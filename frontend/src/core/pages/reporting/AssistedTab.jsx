import React from 'react'
import { Link } from 'react-router-dom'

/** Une part en pour cent, ou un tiret sans décision. */
const share = (n, decided) => (decided ? `${n} %` : '—')

/**
 * Onglet Fonctionnalités assistées (REP-70, constat 10 de l'audit du 2026-11-30) : pour les gestionnaires,
 * la qualité des suggestions du tri assisté par champ (TRI-15), des propositions de la CMDB assistée par
 * tâche (CMA-13) et des brouillons de la rédaction assistée par tâche (RED-11), créés sur la période, dans
 * leurs périmètres. Une fonctionnalité coupée n'a pas sa partie.
 */
export default function AssistedTab({ data }) {
  return (
    <div className="report-body">
      <p className="muted small">Les suggestions et propositions créées sur la période, dans vos périmètres : la part acceptée telle quelle,
        corrigée (une autre valeur retenue), rejetée, ou laissée sans décision ; celles qui attendent ne comptent pas encore.</p>
      {data.triage && (
        <div className="card">
          <h3 className="card-title">Tri assisté des tickets</h3>
          <Table rows={data.triage.fields} first="Champ" label={r => r.label} last="Laissées" lastShare={r => r.leftShare} />
        </div>)}
      {data.cmdb && (
        <div className="card">
          <h3 className="card-title">CMDB assistée</h3>
          <Table rows={data.cmdb.tasks} first="Tâche" label={r => r.label} last="Expirées" lastShare={r => r.expiredShare} />
          <p className="muted small">Décider les propositions : <Link to="/configuration/assisted">CMDB assistée</Link>.</p>
        </div>)}
      {data.drafting && (
        <div className="card">
          <h3 className="card-title">Rédaction assistée</h3>
          <Table rows={data.drafting.tasks} first="Tâche" label={r => r.label} last="Expirés" lastShare={r => r.expiredShare} />
          <p className="muted small">Brouillons relus par leur seul demandeur : accepté tel quel, corrigé (le texte retouché), rejeté (écarté ou refait).</p>
        </div>)}
    </div>
  )
}

function Table({ rows, first, label, last, lastShare }) {
  return (
    <div className="table-scroll">
      <table className="compact">
        <thead><tr><th scope="col">{first}</th><th scope="col">Décidées</th><th scope="col">Acceptées</th><th scope="col">Corrigées</th>
          <th scope="col">Rejetées</th><th scope="col">{last}</th><th scope="col">En attente</th></tr></thead>
        <tbody>{rows.map(r => (
          <tr key={label(r)}>
            <td>{label(r)}</td><td>{r.decided}</td>
            <td>{share(r.acceptedShare, r.decided)}</td><td>{share(r.correctedShare, r.decided)}</td>
            <td>{share(r.rejectedShare, r.decided)}</td><td>{share(lastShare(r), r.decided)}</td><td>{r.pending}</td>
          </tr>))}</tbody>
      </table>
    </div>
  )
}

export const assistedCsv = (d) => [
  ...(d?.triage ? [{ title: 'Tri assisté des tickets', header: ['Champ', 'Décidées', 'Acceptées (%)', 'Corrigées (%)', 'Rejetées (%)', 'Laissées (%)', 'En attente'],
    rows: d.triage.fields.map(f => [f.label, f.decided, f.acceptedShare, f.correctedShare, f.rejectedShare, f.leftShare, f.pending]) }] : []),
  ...(d?.cmdb ? [{ title: 'CMDB assistée', header: ['Tâche', 'Décidées', 'Acceptées (%)', 'Corrigées (%)', 'Rejetées (%)', 'Expirées (%)', 'En attente'],
    rows: d.cmdb.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
  ...(d?.drafting ? [{ title: 'Rédaction assistée', header: ['Tâche', 'Décidés', 'Acceptés (%)', 'Corrigés (%)', 'Rejetés (%)', 'Expirés (%)', 'En attente'],
    rows: d.drafting.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
]
