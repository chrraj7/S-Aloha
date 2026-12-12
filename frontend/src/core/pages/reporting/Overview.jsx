import React from 'react'
import { Link } from 'react-router-dom'
import { ColumnChart, Kpi, ScoreRing, Tolerance } from './charts'
import { date, fmt } from './exportCsv'
import DataTable from '../../components/DataTable'

const LEVEL_TONE = { Good: 't-done', Degraded: 't-wait', Critical: 't-bad' }
const PRIORITY = { Critical: 'P1', High: 'P2', Medium: 'P3', Low: 'P4' }

/** Onglet Synthèse globale (REP-01 à REP-06). */
export default function Overview({ data }) {
  const { health, kpis } = data
  return (
    <div className="report-body">
      <section className={`health ${LEVEL_TONE[health.level]}`} aria-label="Health score">
        <ScoreRing score={health.score} tone={LEVEL_TONE[health.level]} />
        <div className="health-body">
          <div className="health-title">Service health: <span className={`badge ${LEVEL_TONE[health.level]}`}>{health.level}</span></div>
          <p className="small">
            {health.factors.some(f => f.penalty > 0)
              ? health.factors.filter(f => f.penalty > 0).map(f => `${f.label} (${f.count}): −${f.penalty}`).join(' · ')
              : 'No degradation factor over the period.'}
          </p>
          <details className="small">
            <summary>How this score is computed</summary>
            <p>100 points, minus a penalty capped per factor: Good from 80, Degraded from 50 to 79, Critical below.</p>
            <ul>{health.factors.map(f => <li key={f.label}>{f.label}: {f.rule}</li>)}</ul>
          </details>
        </div>
      </section>

      <div className="kpi-row">
        {/* Constat 7 : un indicateur de l'instant le dit, la période ne le règle pas. */}
        <Kpi value={kpis.majorIncidentsOpen} label="Major incidents in progress" sub="Right now, outside the period"
          alert={kpis.majorIncidentsOpen > 0 ? 'Alert: to handle first' : null} />
        <Kpi value={fmt(kpis.slaRate)} suffix=" %" label="Resolution within SLA"
          sub={kpis.slaMeasured ? `out of ${kpis.slaMeasured} incident(s) resolved with an SLA` : 'No incident resolved with an SLA'} />
        <Kpi value={kpis.changesThisWeek} label="Changes scheduled this week" sub="Current week, outside the period" />
        <Kpi value={kpis.projectsAtRisk} label="Projects at risk or late"
          sub={data.projectsAtRisk.slice(0, 3).map(p => p.reference).join(', ') || null} />
      </div>

      <div className="report-grid wide">
        <ColumnChart title="Cross volumes" days={data.volume} series={[
          { key: 'incidents', label: 'Incidents created', slot: 1 },
          { key: 'requests', label: 'Requests created', slot: 2 },
          { key: 'changes', label: 'Changes implemented', slot: 3 },
        ]} />
        <figure className="card chart-card">
          {/* Constat 8 : un compte par priorité, pas une matrice impact × urgence. */}
          <figcaption><h3>Open incidents and problems by priority</h3></figcaption>
          <p className="muted small">Right now, outside the period.</p>
          <div className="priority-matrix">
            {data.priorityMatrix.map(m => (
              <div key={m.level} className="pm-cell">
                <span className={`badge ${PRIORITY[m.level]}`}>{m.level}</span>
                <div><b>{m.incidents}</b> incident(s)</div>
                <div><b>{m.problems}</b> problem(s)</div>
              </div>
            ))}
          </div>
        </figure>
      </div>

      {data.projectsAtRisk.length > 0 && (
        <div className="card">
          <h3 className="card-title">Projects at risk or late</h3>
          <DataTable compact rows={data.projectsAtRisk} columns={[
            { h: 'Project', v: p => <><Link to={`/projects/${p.id}`}>{p.reference}</Link> {p.title}</> },
            { h: 'Schedule', v: p => <Tolerance value={p.time} /> },
            { h: 'Cost', v: p => <Tolerance value={p.cost} /> },
          ]} />
        </div>
      )}
    </div>
  )
}

export const overviewCsv = (d) => [
  { title: 'Health score', header: ['Factor', 'Count', 'Penalty', 'Rule'],
    rows: [...d.health.factors.map(f => [f.label, f.count, f.penalty, f.rule]), ['Score', '', d.health.score, d.health.level]] },
  { title: 'Key indicators', header: ['Indicator', 'Value'], rows: [
    ['Major incidents in progress (right now)', d.kpis.majorIncidentsOpen],
    ['Resolution within SLA (%)', d.kpis.slaRate],
    ['Incidents resolved with an SLA', d.kpis.slaMeasured],
    ['Changes scheduled this week (current week)', d.kpis.changesThisWeek],
    ['Projects at risk or late', d.kpis.projectsAtRisk]] },
  { title: 'Cross volumes', header: ['Day', 'Incidents', 'Requests', 'Changes'],
    rows: d.volume.map(v => [date(v.date), v.incidents, v.requests, v.changes]) },
  { title: 'Open incidents and problems by priority (right now)', header: ['Priority', 'Open incidents', 'Open problems'],
    rows: d.priorityMatrix.map(m => [m.level, m.incidents, m.problems]) },
  { title: 'Projects at risk', header: ['Reference', 'Title', 'Schedule', 'Cost'],
    rows: d.projectsAtRisk.map(p => [p.reference, p.title, p.time, p.cost]) },
]
