import React from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi, Tolerance } from './charts'
import { dateTime, fmt, zoned } from './exportCsv'
import { calendarDayMonthFr, dateTimeFr, shiftDay, startOfDay, todayIso } from '../../fields'
import DataTable from '../../components/DataTable'

const DAY = 86400000
const RISK_TONE = (score) => score >= 15 ? 't-bad' : score >= 8 ? 't-wait' : 't-done'

/** Calendrier simplifié des changements à venir (REP-33) : une barre par changement sur 30 jours. */
function Gantt({ items }) {
  // ORG-12 : l'échelle part de minuit, heure de l'organisation.
  const today = todayIso()
  const start = startOfDay(today)
  const span = 30 * DAY
  const pos = (d) => Math.max(0, Math.min(100, ((new Date(d) - start) / span) * 100))
  const weeks = [0, 7, 14, 21, 28]
  return (
    <figure className="card chart-card">
      <figcaption><h3>Changes in the next 30 days</h3></figcaption>
      <div className="chart-legend">
        <span><i className="swatch c3" />Standard</span><span><i className="swatch c1" />Normal</span><span><i className="swatch c2" />Urgent</span>
      </div>
      {items.length === 0 ? <p className="muted small">No change scheduled.</p> : (
        <div className="gantt" role="list">
          <div className="gantt-scale" aria-hidden>
            {weeks.map(w => <span key={w} style={{ left: `${(w / 30) * 100}%` }}>{calendarDayMonthFr(shiftDay(today, w))}</span>)}
          </div>
          {items.map(c => {
            const left = pos(c.plannedStart)
            const width = Math.max(1.2, pos(c.plannedEnd ?? c.plannedStart) - left)
            return (
              <div className="gantt-row" role="listitem" key={c.id}>
                <div className="gantt-head">
                  <span className="lbl"><Link to={`/changes/${c.id}`}>{c.reference}</Link> {c.title}</span>
                  <span className="val">{c.changeType} · {dateTimeFr(c.plannedStart)}</span>
                </div>
                <div className="gantt-track" title={`${dateTimeFr(c.plannedStart)} → ${dateTimeFr(c.plannedEnd)}`}>
                  <div className={`gantt-bar type-${c.changeType}`} style={{ left: `${left}%`, width: `${width}%` }} />
                </div>
              </div>)
          })}
        </div>
      )}
    </figure>
  )
}

/** Matrice 5 × 5 des risques projets ouverts (REP-34) : probabilité en lignes, impact en colonnes. */
export function RiskMatrix({ cells }) {
  const at = (p, i) => cells.find(c => c.probability === p && c.impact === i)
  return (
    <figure className="card chart-card">
      <figcaption><h3>Project risk matrix (impact × probability)</h3></figcaption>
      <div className="risk-matrix" role="table" aria-label="Open risks by probability and impact">
        {[5, 4, 3, 2, 1].map(p => (
          <div className="rm-row" role="row" key={p}>
            <span className="rm-axis" role="rowheader">P{p}</span>
            {[1, 2, 3, 4, 5].map(i => {
              const c = at(p, i)
              return (
                <span key={i} role="cell" className={`rm-cell ${RISK_TONE(p * i)}${c ? ' filled' : ''}`}
                  title={c ? c.risks.map(r => `${r.project} — ${r.title}`).join('\n') : `Score ${p * i}`}>
                  {c ? c.count : ''}
                </span>)
            })}
          </div>))}
        <div className="rm-row" role="row">
          <span className="rm-axis" />
          {[1, 2, 3, 4, 5].map(i => <span key={i} className="rm-axis" role="columnheader">I{i}</span>)}
        </div>
      </div>
      <p className="muted small chart-note">Number of open risks per cell. Shade: probability × impact score (critical from 15).</p>
    </figure>
  )
}

/**
 * Avancement et tolérances des projets en cours ou suspendus (REP-32, REP-05). `portfolio` : la
 * vue de l'espace Projets (PRJ-35), tolérances juste après le projet (elles restent lisibles sur
 * un écran étroit) et colonne du statut.
 */
export function ProjectsProgress({ projects, portfolio = false }) {
  const tolerances = [{ h: 'Schedule', v: p => <Tolerance value={p.tolerance.time} /> }, { h: 'Cost', v: p => <Tolerance value={p.tolerance.cost} /> }]
  const method = { h: 'Method', v: p => p.method }
  return (
    <div className="card">
      <h3 className="card-title">Project progress</h3>
      {projects.length === 0 ? <p className="muted small">No project in progress.</p> : (
        <DataTable compact rows={projects} columns={[
          { h: 'Project', v: p => <><Link to={`/projects/${p.id}`}>{p.reference}</Link> {p.title}</> },
          ...(portfolio ? tolerances : [method]),
          { h: 'Progress', v: p => p.progress != null && (
            <span className="progress"><span className="bar-track"><span className="bar" style={{ width: `${p.progress}%` }} /></span>{p.progress} %</span>) },
          ...(portfolio ? [method, { h: 'Status', v: p => p.status }] : tolerances),
        ]} />
      )}
    </div>
  )
}

/** Onglet Changements & projets (REP-30 à REP-34). */
export default function ChangesProjectsTab({ data }) {
  const { kpis } = data
  const type = (t) => kpis.byType.find(x => x.type === t)?.count ?? 0
  return (
    <div className="report-body">
      <div className="kpi-row">
        <Kpi value={fmt(kpis.successRate)} suffix=" %" label="Change success rate"
          sub={kpis.implemented ? `out of ${kpis.implemented} change(s) implemented` : 'No change implemented'} />
        <Kpi value={type('Emergency')} label="Emergency changes"
          sub={`${kpis.urgentShare == null ? '—' : fmt(kpis.urgentShare) + ' %'} of changes created · ${type('Standard')} standard(s), ${type('Normal')} normal`} />
        <Kpi value={fmt(kpis.projectsProgress, 0)} suffix=" %" label="Average project progress"
          sub={`${kpis.activeProjects} project(s) in progress or suspended`} />
        <Kpi value={data.projects.filter(p => p.tolerance.time === 'Out of tolerance' || p.tolerance.cost === 'Out of tolerance').length}
          label="Projects out of tolerance" />
      </div>
      {/* CHG-33 à CHG-35 */}
      <div className="kpi-row">
        <Kpi value={fmt(kpis.incidentAfterChange)} suffix=" %" label="Changes followed by an incident"
          sub={`${kpis.incidentAfterChangeCount ?? 0} linked to an incident within 7 days of their implementation`} />
        <Kpi value={fmt(kpis.authorizationHours)} suffix=" h" label="Average authorisation time" sub="Normal and emergency changes" />
        <Kpi value={fmt(kpis.slotRespect)} suffix=" %" label="Slot compliance" sub={`out of ${kpis.slotMeasured ?? 0} change(s) with actual dates filled in`} />
      </div>

      <div className="report-grid">
        <Gantt items={data.upcoming} />
        <RiskMatrix cells={data.riskMatrix} />
      </div>

      {/* CHG-32 : part des changements urgents, mois par mois. */}
      <div className="report-grid">
        <HBars title="Share of emergency changes, by month" unit=" %" max={100}
          data={(kpis.urgentByMonth ?? []).map(m => ({ label: m.month, count: m.percent ?? 0 }))}
          note="Emergency changes / changes created in the month." />
      </div>

      <ProjectsProgress projects={data.projects} />
    </div>
  )
}

export const changesProjectsCsv = (d) => [
  { title: 'Indicators', header: ['Indicator', 'Value'], rows: [
    ['Change success rate (%)', d.kpis.successRate], ['Changes implemented', d.kpis.implemented],
    ...d.kpis.byType.map(t => [`${t.type} changes created`, t.count]),
    ['Share of emergency changes (%)', d.kpis.urgentShare ?? ''],
    ...(d.kpis.urgentByMonth ?? []).map(m => [`Emergency changes, ${m.month} (%)`, m.percent ?? '']),
    ['Changes followed by an incident (%)', d.kpis.incidentAfterChange ?? ''], ['Average authorisation time (hours)', d.kpis.authorizationHours ?? ''],
    ['Slot compliance (%)', d.kpis.slotRespect ?? ''],
    ['Average project progress (%)', d.kpis.projectsProgress], ['Projects in progress', d.kpis.activeProjects]] },
  { title: 'Changes in the next 30 days', header: ['Reference', 'Title', 'Type', 'Risk', 'Status', zoned('Start'), zoned('End')],
    rows: d.upcoming.map(c => [c.reference, c.title, c.changeType, c.risk, c.status, dateTime(c.plannedStart), dateTime(c.plannedEnd)]) },
  { title: 'Projects', header: ['Reference', 'Title', 'Method', 'Progress (%)', 'Schedule', 'Cost'],
    rows: d.projects.map(p => [p.reference, p.title, p.method, p.progress, p.tolerance.time, p.tolerance.cost]) },
  { title: 'Open project risks', header: ['Project', 'Risk', 'Probability', 'Impact', 'Score'],
    rows: d.riskMatrix.flatMap(c => c.risks.map(r => [r.project, r.title, c.probability, c.impact, c.probability * c.impact])) },
]
