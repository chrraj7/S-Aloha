import React from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi } from './charts'
import { dueDate, fmt } from './exportCsv'
import { dueDateFr } from '../../fields'
import DataTable from '../../components/DataTable'

/** Onglet Demandes (REP-60 à REP-63 : indicateurs REQ-40 à REQ-43). */
export default function RequestsTab({ data }) {
  const { kpis } = data
  return (
    <div className="report-body">
      <div className="kpi-row">
        <Kpi value={fmt(kpis.fulfillmentHours)} suffix=" h" label="Average handling time" sub={`${kpis.fulfilled} fulfilled request(s)`} />
        <Kpi value={fmt(kpis.onTime)} suffix=" %" label="Deadline compliance" sub={`out of ${kpis.dated} request(s) with a due date`} />
        <Kpi value={fmt(kpis.approvalRate)} suffix=" %" label="Approval rate" sub={`${kpis.decisions} decision(s)`} />
        <Kpi value={fmt(kpis.satisfaction)} suffix=" / 5" label="Average satisfaction" sub={`${kpis.ratings} avis`} />
        <Kpi value={kpis.overdue} label="Overdue requests" sub={`${kpis.open} open`} />
      </div>

      <div className="report-grid">
        <HBars title="Satisfaction ratings, by score" data={data.scores.map(s => ({ label: `${s.score} / 5`, count: s.count }))} />
      </div>

      <div className="card">
        <h3 className="card-title">By catalogue template</h3>
        {data.byItem.length === 0 ? <p className="muted small">No request over the period.</p> : (
          <DataTable compact rows={data.byItem} rowKey={i => i.item} columns={[
            { h: 'Template', v: i => i.item },
            { h: 'Created', v: i => i.created },
            { h: 'Average time', v: i => i.fulfillmentHours == null ? null : `${fmt(i.fulfillmentHours)} h` },
            { h: 'Deadline compliance', v: i => i.onTime == null ? null : `${fmt(i.onTime)} %` },
            { h: 'Approbation', v: i => i.approvalRate == null ? null : `${fmt(i.approvalRate)} %` },
            { h: 'Satisfaction', v: i => i.satisfaction == null ? null : `${fmt(i.satisfaction)} / 5` },
          ]} />
        )}
      </div>

      <div className="card">
        <h3 className="card-title">Overdue requests</h3>
        {data.watch.length === 0 ? <p className="muted small">No overdue request.</p> : (
          <DataTable compact rows={data.watch} columns={[
            { h: 'Request', v: w => <><Link to={`/requests/${w.id}`}>{w.reference}</Link> {w.title}</> },
            { h: 'Template', v: w => w.item },
            { h: 'Status', v: w => w.status },
            { h: 'Owner', v: w => w.ownerDisplayName },
            { h: 'Due date', v: w => dueDateFr(w.dueDate) },
          ]} />
        )}
      </div>
    </div>
  )
}

export const requestsCsv = (d) => [
  { title: 'Indicators', header: ['Indicator', 'Value'], rows: [
    ['Average handling time (hours)', d.kpis.fulfillmentHours], ['Fulfilled requests', d.kpis.fulfilled],
    ['Deadline compliance (%)', d.kpis.onTime], ['Requests with a due date', d.kpis.dated],
    ['Approval rate (%)', d.kpis.approvalRate], ['Decisions', d.kpis.decisions],
    ['Average satisfaction (out of 5)', d.kpis.satisfaction], ['Avis', d.kpis.ratings],
    ['Open requests', d.kpis.open], ['Overdue requests', d.kpis.overdue]] },
  { title: 'By catalogue template', header: ['Template', 'Created', 'Average time (hours)', 'Deadline compliance (%)', 'Approbation (%)', 'Satisfaction (out of 5)'],
    rows: d.byItem.map(i => [i.item, i.created, i.fulfillmentHours, i.onTime, i.approvalRate, i.satisfaction]) },
  { title: 'Ratings by score', header: ['Score', 'Ratings'], rows: d.scores.map(s => [s.score, s.count]) },
  { title: 'Overdue requests', header: ['Reference', 'Title', 'Template', 'Status', 'Owner', 'Due date'],
    rows: d.watch.map(w => [w.reference, w.title, w.item, w.status, w.ownerDisplayName ?? '', dueDate(w.dueDate)]) },
]
