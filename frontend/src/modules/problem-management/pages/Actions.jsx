import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import Notice from '../../../core/components/Notice'
import { calendarFr, todayIso } from '../../../core/fields'
import StatusBadge from '../../../core/components/StatusBadge'
import DataTable from '../../../core/components/DataTable'

/**
 * Cross-cutting follow-up of corrective actions. F15, findings 20 and 21: each action leads to its record
 * (the problem, actions tab, anchored on it); the delay is spelled out.
 */
/**
 * A corrective action is overdue from the DAY AFTER its due date, as on the API side (M6): we compare
 * YYYY-MM-DD dates, not an instant at midnight UTC. Shared with the problem record, which says it the same way.
 */
export const overdue = a => !!a.dueDate && !['Done', 'Cancelled'].includes(a.status) && a.dueDate.slice(0, 10) < todayIso()

export default function Actions() {
  const fid = useId()
  const [items, setItems] = useState([])
  const [status, setStatus] = useState('')
  const [mine, setMine] = useState(false)
  const [error, setError] = useState('')
  const me = getUser()?.username

  const load = () => api.actions.all({ ...(status && { status }), ...(mine && { assignee: me }) })
    .then(setItems).catch(e => setError(e.message))
  useEffect(() => { load() }, [status, mine])


  return (
    <>
      <h1 className="page-title">Corrective actions</h1>
      <p className="page-sub">Cross-cutting follow-up of actions and their RACI assignments.</p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="registry-toolbar">
        <div className="field"><label htmlFor={fid + '-s'}>Status</label>
          <select id={fid + '-s'} value={status} onChange={e => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            <option>To do</option><option>In progress</option><option>Done</option><option>Cancelled</option>
          </select></div>
        <label className="check registry-mine">
          <input type="checkbox" checked={mine} onChange={e => setMine(e.target.checked)} />
          Mes affectations
        </label>
      </div>

      <DataTable wrap={false} rows={items} empty="No action to display." columns={[
        { h: 'Action', cell: 'title', v: a => <Link to={`/problems/${a.problem.id}#action-${a.id}`}><b>{a.title}</b></Link> },
        { h: 'Problem', cell: 'wide', v: a => <><Link to={'/problems/' + a.problem.id}>{a.problem.reference}</Link> — {a.problem.title}</> },
        { h: 'Status', v: a => <StatusBadge status={a.status} /> },
        { h: 'Due date', v: a => <span style={overdue(a) ? { color: 'var(--accent-red)', fontWeight: 700 } : undefined}>
          {calendarFr(a.dueDate)}
          {overdue(a) && <span className="badge t-bad trailing">late</span>}</span> },
        { h: 'RACI', cell: 'wide', v: a => a.raci.length > 0 && a.raci.map(r => (
          <span className="chip" key={r.id}>
            <span className={'badge ' + r.role}>{r.role}</span>{r.assigneeDisplayName}
          </span>)) },
      ]} />
    </>
  )
}
