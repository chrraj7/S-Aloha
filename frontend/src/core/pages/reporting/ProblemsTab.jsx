import React from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi } from './charts'
import { day, fmt } from './exportCsv'
import { calendarFr } from '../../fields'
import DataTable from '../../components/DataTable'

/** Onglet Problèmes (REP-20 à REP-25). */
export default function ProblemsTab({ data }) {
  const { kpis, actions } = data
  const funnelMax = Math.max(1, ...data.funnel.map(f => f.count))
  return (
    <div className="report-body">
      <div className="kpi-row">
        <Kpi value={kpis.open} label="Open problems" />
        <Kpi value={kpis.knownErrors} label="Known errors" />
        <Kpi value={fmt(kpis.incidentsPerProblem)} label="Linked incidents per problem (average)" />
        <Kpi value={kpis.rcaPending} label="Root causes awaiting validation"
          sub="Analysis concluded, root cause not yet validated" />
        {/* PRB-33, PRB-35 */}
        <Kpi value={fmt(kpis.rootCauseRate)} suffix=" %" label="Problems closed with a root cause" />
        <Kpi value={kpis.recurrences} label="Recurrences after fix" sub="New incident on a resolved problem, over the period"
          alert={kpis.recurrences > 0 ? 'To review: the fix does not hold' : null} />
      </div>

      <div className="report-grid">
        <figure className="card chart-card">
          <figcaption><h3>Resolution funnel</h3></figcaption>
          <ol className="funnel">
            {data.funnel.map(f => (
              <li key={f.stage} className={f.count > 0 ? undefined : 'is-zero'}>
                <span className="lbl">{f.stage}</span>
                <div className="bar-track"><div className="bar" style={{ width: `${(f.count / funnelMax) * 100}%` }} /></div>
                <span className="val">{f.count}</span>
              </li>))}
          </ol>
          <p className="muted small chart-note">Where each problem stands today. Fix scheduled: an open corrective action or a linked change.</p>
        </figure>
        <HBars title="Top 5 services generating problems"
          data={data.topServices.map(s => ({ label: s.label, count: s.count, hint: `· ${s.incidents} linked incident(s)` }))}
          empty="No problem attached to a service." />
      </div>

      <div className="card">
        <h3 className="card-title">Corrective actions</h3>
        <div className="mini-kpis">
          <span><b>{actions.open}</b> open</span>
          <span className={actions.overdue ? 'is-bad' : ''}><b>{actions.overdue}</b> late</span>
          <span><b>{actions.done}</b> completed over the period</span>
        </div>
        {actions.overdueList.length === 0 ? <p className="muted small">No overdue action.</p> : (
          <DataTable compact rows={actions.overdueList} columns={[
            { h: 'Action', v: a => a.title },
            { h: 'Problem', v: a => <Link to={`/problems/${a.problem.id}`}>{a.problem.reference}</Link> },
            { h: 'Due date', v: a => calendarFr(a.dueDate) },
            { h: 'Responsible (R)', v: a => a.responsibles.join(', ') },
          ]} />
        )}
      </div>

      {/* PRB-34 : problèmes qui regroupent le plus d'incidents. */}
      <div className="card">
        <h3 className="card-title">Problems with the most incidents</h3>
        {(data.topProblems ?? []).length === 0 ? <p className="muted small">No incident linked to a problem.</p> : (
          <DataTable compact rows={data.topProblems} columns={[
            { h: 'Problem', v: p => <><Link to={`/problems/${p.id}`}>{p.reference}</Link> {p.title}</> },
            { h: 'Status', v: p => p.status },
            { h: 'Linked incidents', v: p => p.incidents },
          ]} />)}
      </div>
    </div>
  )
}

export const problemsCsv = (d) => [
  { title: 'Indicators', header: ['Indicator', 'Value'], rows: [
    ['Open problems', d.kpis.open], ['Known errors', d.kpis.knownErrors],
    ['Linked incidents per problem', d.kpis.incidentsPerProblem], ['Root causes awaiting validation', d.kpis.rcaPending],
    ['Problems closed with a root cause (%)', d.kpis.rootCauseRate], ['Recurrences after fix', d.kpis.recurrences]] },
  { title: 'Problems with the most incidents', header: ['Reference', 'Title', 'Status', 'Linked incidents'], rows: (d.topProblems ?? []).map(p => [p.reference, p.title, p.status, p.incidents]) },
  { title: 'Resolution funnel', header: ['Step', 'Problems'], rows: d.funnel.map(f => [f.stage, f.count]) },
  { title: 'Top 5 services', header: ['Service', 'Problems', 'Linked incidents'], rows: d.topServices.map(s => [s.label, s.count, s.incidents]) },
  { title: 'Corrective actions', header: ['Open', 'Late', 'Completed over the period'], rows: [[d.actions.open, d.actions.overdue, d.actions.done]] },
  { title: 'Overdue actions', header: ['Action', 'Problem', 'Due date', 'Owner'],
    rows: d.actions.overdueList.map(a => [a.title, a.problem.reference, day(a.dueDate), a.responsibles.join(', ')]) },
]
