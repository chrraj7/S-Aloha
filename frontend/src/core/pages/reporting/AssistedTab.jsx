import React from 'react'
import { Link } from 'react-router-dom'
import DataTable from '../../components/DataTable'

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
          <h3 className="card-title">Assisted ticket triage</h3>
          <Table rows={data.triage.fields} first="Champ" label={r => r.label} last="Laissées" lastShare={r => r.leftShare} />
        </div>)}
      {data.cmdb && (
        <div className="card">
          <h3 className="card-title">Assisted CMDB</h3>
          <Table rows={data.cmdb.tasks} first="Task" label={r => r.label} last="Expirées" lastShare={r => r.expiredShare} />
          <p className="muted small">Décider les propositions : <Link to="/configuration/assisted">Assisted CMDB</Link>.</p>
        </div>)}
      {data.drafting && (
        <div className="card">
          <h3 className="card-title">Assisted drafting</h3>
          <Table rows={data.drafting.tasks} first="Task" label={r => r.label} last="Expirés" lastShare={r => r.expiredShare} />
          <p className="muted small">Brouillons relus par leur seul demandeur : accepté tel quel, corrigé (le texte retouché), rejeté (écarté ou refait).</p>
        </div>)}
    </div>
  )
}

function Table({ rows, first, label, last, lastShare }) {
  return (
    <DataTable compact rows={rows} rowKey={label} columns={[
      { h: first, v: label },
      { h: 'Décidées', v: r => r.decided },
      { h: 'Acceptées', v: r => share(r.acceptedShare, r.decided) },
      { h: 'Corrigées', v: r => share(r.correctedShare, r.decided) },
      { h: 'Rejetées', v: r => share(r.rejectedShare, r.decided) },
      { h: last, v: r => share(lastShare(r), r.decided) },
      { h: 'On hold', v: r => r.pending },
    ]} />
  )
}

export const assistedCsv = (d) => [
  ...(d?.triage ? [{ title: 'Assisted ticket triage', header: ['Champ', 'Décidées', 'Acceptées (%)', 'Corrigées (%)', 'Rejetées (%)', 'Laissées (%)', 'On hold'],
    rows: d.triage.fields.map(f => [f.label, f.decided, f.acceptedShare, f.correctedShare, f.rejectedShare, f.leftShare, f.pending]) }] : []),
  ...(d?.cmdb ? [{ title: 'Assisted CMDB', header: ['Task', 'Décidées', 'Acceptées (%)', 'Corrigées (%)', 'Rejetées (%)', 'Expirées (%)', 'On hold'],
    rows: d.cmdb.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
  ...(d?.drafting ? [{ title: 'Assisted drafting', header: ['Task', 'Décidés', 'Acceptés (%)', 'Corrigés (%)', 'Rejetés (%)', 'Expirés (%)', 'On hold'],
    rows: d.drafting.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
]
