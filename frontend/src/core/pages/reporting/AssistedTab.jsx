import React from 'react'
import { Link } from 'react-router-dom'
import DataTable from '../../components/DataTable'

/** A share in per cent, or a dash without a decision. */
const share = (n, decided) => (decided ? `${n} %` : '—')

/**
 * Assisted features tab (REP-70, finding 10 of the 2026-11-30 audit): for managers,
 * the quality of assisted triage suggestions per field (TRI-15), of Assisted CMDB proposals per
 * task (CMA-13) and of assisted drafting drafts per task (RED-11), created over the period, in
 * their perimeters. A switched-off feature does not get its part.
 */
export default function AssistedTab({ data }) {
  return (
    <div className="report-body">
      <p className="muted small">The suggestions and proposals created over the period, in your perimeters: the share accepted as is, corrected (another value kept), rejected, or left without a decision; those still waiting do not count yet.</p>
      {data.triage && (
        <div className="card">
          <h3 className="card-title">Assisted ticket triage</h3>
          <Table rows={data.triage.fields} first="Field" label={r => r.label} last="Left" lastShare={r => r.leftShare} />
        </div>)}
      {data.cmdb && (
        <div className="card">
          <h3 className="card-title">Assisted CMDB</h3>
          <Table rows={data.cmdb.tasks} first="Task" label={r => r.label} last="Expired" lastShare={r => r.expiredShare} />
          <p className="muted small">Decide the proposals: <Link to="/configuration/assisted">Assisted CMDB</Link>.</p>
        </div>)}
      {data.drafting && (
        <div className="card">
          <h3 className="card-title">Assisted drafting</h3>
          <Table rows={data.drafting.tasks} first="Task" label={r => r.label} last="Expired" lastShare={r => r.expiredShare} />
          <p className="muted small">Drafts reviewed by their requester only: accepted as is, corrected (text edited), rejected (discarded or redone).</p>
        </div>)}
    </div>
  )
}

function Table({ rows, first, label, last, lastShare }) {
  return (
    <DataTable compact rows={rows} rowKey={label} columns={[
      { h: first, v: label },
      { h: 'Decided', v: r => r.decided },
      { h: 'Accepted', v: r => share(r.acceptedShare, r.decided) },
      { h: 'Corrected', v: r => share(r.correctedShare, r.decided) },
      { h: 'Rejected', v: r => share(r.rejectedShare, r.decided) },
      { h: last, v: r => share(lastShare(r), r.decided) },
      { h: 'On hold', v: r => r.pending },
    ]} />
  )
}

export const assistedCsv = (d) => [
  ...(d?.triage ? [{ title: 'Assisted ticket triage', header: ['Field', 'Decided', 'Accepted (%)', 'Corrected (%)', 'Rejected (%)', 'Left (%)', 'On hold'],
    rows: d.triage.fields.map(f => [f.label, f.decided, f.acceptedShare, f.correctedShare, f.rejectedShare, f.leftShare, f.pending]) }] : []),
  ...(d?.cmdb ? [{ title: 'Assisted CMDB', header: ['Task', 'Decided', 'Accepted (%)', 'Corrected (%)', 'Rejected (%)', 'Expired (%)', 'On hold'],
    rows: d.cmdb.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
  ...(d?.drafting ? [{ title: 'Assisted drafting', header: ['Task', 'Decided', 'Accepted (%)', 'Corrected (%)', 'Rejected (%)', 'Expired (%)', 'On hold'],
    rows: d.drafting.tasks.map(t => [t.label, t.decided, t.acceptedShare, t.correctedShare, t.rejectedShare, t.expiredShare, t.pending]) }] : []),
]
