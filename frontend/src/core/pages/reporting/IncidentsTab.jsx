import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi, LineChart } from './charts'
import { date, dateTime, fmt, zoned } from './exportCsv'
import { dateTimeFr } from '../../fields'
import DataTable from '../../components/DataTable'

const SLA_TONE = { 'SLA breached': 't-bad', 'SLA at risk': 't-wait', 'Within SLA': 't-done', 'No SLA': 't-closed' }

/** Onglet Incidents (REP-10 à REP-15). */
export default function IncidentsTab({ data }) {
  const { kpis } = data
  const [filter, setFilter] = useState('')
  const [q, setQ] = useState('')
  const watch = data.watch.filter(w =>
    (!filter || (filter === 'major' ? w.isMajor : w.sla === filter))
    && (!q || `${w.reference} ${w.title} ${w.affectedService}`.toLowerCase().includes(q.toLowerCase())))
  return (
    <div className="report-body">
      <div className="kpi-row">
        <Kpi value={fmt(kpis.mttrHours)} suffix=" h" label="MTTR — mean time to resolve" sub={`${kpis.resolved} resolved incident(s)`} />
        <Kpi value={fmt(kpis.mttdHours)} suffix=" h" label="MTTD — mean time to detect"
          sub={kpis.mttdMeasured ? `out of ${kpis.mttdMeasured} incident(s) with an observed start` : 'Observed start never filled in'} />
        <Kpi value={fmt(kpis.fcr)} suffix=" %" label="First contact resolution (FCR)" />
        <Kpi value={kpis.open} label="Open incidents" />
        {/* INC-31, INC-33 */}
        <Kpi value={fmt(kpis.responseHours)} suffix=" h" label="Average response time" />
        <Kpi value={fmt(kpis.reopenRate)} suffix=" %" label="Reopening rate" sub="of incidents resolved over the period" />
      </div>

      <div className="report-grid">
        <LineChart title="Burn-up: created and resolved, cumulative" days={data.burnUp} series={[
          { key: 'created', label: 'Created (cumulative)', short: 'created', slot: 1 },
          { key: 'resolved', label: 'Resolved (cumulative)', short: 'resolved', slot: 3 },
        ]} />
        <HBars title="Open backlog, by age" data={data.backlog.map(b => ({ label: b.bucket, count: b.count }))}
          note="All open incidents, whatever the period." />
        <HBars title="Incidents created, by category" data={data.byCategory.map(c => ({ label: c.label, count: c.count }))} />
        <HBars title="Incidents created, by service" data={data.byService.map(c => ({ label: c.label, count: c.count }))} />
      </div>

      <div className="card">
        <div className="card-head">
          <h3 className="card-title">Incidents to follow up: major, SLA at risk or breached</h3>
          <div className="inline-filters no-print">
            <select aria-label="Filter the incidents to follow up" value={filter} onChange={e => setFilter(e.target.value)}>
              <option value="">All</option>
              <option value="major">Major</option>
              <option value="SLA breached">SLA breached</option>
              <option value="SLA at risk">SLA at risk</option>
            </select>
            <input type="search" placeholder="Reference, title, service…" aria-label="Search" value={q} onChange={e => setQ(e.target.value)} />
          </div>
        </div>
        {watch.length === 0 ? <p className="muted small">No incident to follow up.</p> : (
          <DataTable compact rows={watch} columns={[
            { h: 'Incident', v: w => <><Link to={`/incidents/${w.id}`}>{w.reference}</Link> {w.title}
              {w.isMajor && <span className="badge t-bad" style={{ marginLeft: 6 }}>Major</span>}</> },
            { h: 'Priority', v: w => <span className={`badge ${w.priority}`}>{w.priority}</span> },
            { h: 'Status', v: w => w.status },
            { h: 'Owner', v: w => w.ownerDisplayName },
            { h: 'Due date', v: w => dateTimeFr(w.resolutionDueAt) },
            { h: 'SLA', v: w => <span className={`badge ${SLA_TONE[w.sla]}`}>{w.sla}</span> },
          ]} />
        )}
      </div>
    </div>
  )
}

export const incidentsCsv = (d) => [
  { title: 'Indicators', header: ['Indicator', 'Value'], rows: [
    ['MTTR (hours)', d.kpis.mttrHours], ['MTTD (hours)', d.kpis.mttdHours], ['Incidents with an observed start', d.kpis.mttdMeasured],
    ['FCR (%)', d.kpis.fcr], ['Resolved incidents', d.kpis.resolved], ['Open incidents', d.kpis.open],
    ['Average response time (hours)', d.kpis.responseHours], ['Reopening rate (%)', d.kpis.reopenRate]] },
  { title: 'Backlog by age', header: ['Age', 'Incidents'], rows: d.backlog.map(b => [b.bucket, b.count]) },
  { title: 'Burn-up', header: ['Day', 'Created (cumulative)', 'Resolved (cumulative)'], rows: d.burnUp.map(b => [date(b.date), b.created, b.resolved]) },
  { title: 'By category', header: ['Category', 'Incidents'], rows: d.byCategory.map(c => [c.label, c.count]) },
  { title: 'By service', header: ['Service', 'Incidents'], rows: d.byService.map(c => [c.label, c.count]) },
  { title: 'Incidents to follow up', header: ['Reference', 'Title', 'Priority', 'Major', 'Status', 'Owner', zoned('Due date'), 'SLA', 'Service'],
    rows: d.watch.map(w => [w.reference, w.title, w.priority, w.isMajor ? 'Yes' : 'No', w.status, w.ownerDisplayName, dateTime(w.resolutionDueAt), w.sla, w.affectedService]) },
]
