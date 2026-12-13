import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import RecordForm, { toForm, toPayload } from '../../../core/components/RecordForm'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

/**
 * Register of a project's items (phases, milestones, deliverables, risks,
 * project issues…): table, adding and editing in a form
 * described like those of the practices (RecordForm).
 * - `segment`: API resource (`/api/projects/{id}/{segment}`);
 * - `fields`, `columns`; `canWrite`: right to add and edit;
 *   `canDelete`: project manager or manager; `actions(row, reload)`:
 *   own buttons (end-of-stage validation…); `toForm(row)`: adapts a
 *   row to the form (date a milestone was reached → "Reached" checkbox).
 */
export default function PartTable({ project, segment, title, hint, fields, columns, canWrite, canDelete, actions, empty, onChanged, toForm: adapt }) {
  const client = api.projects.parts(project.id, segment)
  const [rows, setRows] = useState(null)
  const [editing, setEditing] = useState(null)        // null, 'new' or the edited item
  const [form, setForm] = useState({})
  const [error, setError] = useState('')
  const frozen = ['Closed', 'Abandoned'].includes(project.status)
  const load = () => client.list().then(setRows).catch(e => setError(e.message))
  useEffect(() => { load() }, [project.id, segment])

  const open = (row) => { setEditing(row ?? 'new'); setForm(toForm(fields, row ? (adapt ? adapt(row) : row) : {})); setError('') }
  const save = () => (editing === 'new' ? client.create(toPayload(fields, form)) : client.update(editing.id, toPayload(fields, form)))
    .then(() => { setEditing(null); load(); onChanged?.() })
    .catch(e => setError(e.message))
  const remove = (row) => confirmAction({ title: 'Delete this item?', confirmLabel: 'Delete', danger: true })
    .then(ok => ok && client.remove(row.id).then(() => { load(); onChanged?.() }).catch(e => setError(e.message)))

  return (
    <div className="card gap-below">
      <div className="part-head">
        <h3 className="part-title">{title}{rows && ` (${rows.length})`}</h3>
        {canWrite && !frozen && editing === null && <button className="btn small" onClick={() => open(null)}>+ Add</button>}
      </div>
      {hint && <p className="muted small para-gap">{hint}</p>}
      {error && <Notice tone="error">{error}</Notice>}
      {editing !== null && (
        <div className="part-form">
          <RecordForm fields={fields} form={form} onChange={patch => setForm(f => ({ ...f, ...patch }))} creating={editing === 'new'} />
          <div className="part-actions">
            <button className="btn small" onClick={save}>Save</button>
            <button className="btn ghost small" onClick={() => setEditing(null)}>Cancel</button>
          </div>
        </div>
      )}
      {rows === null ? <Loading lines={1} />
        : rows.length === 0 ? <p className="muted small">{empty}</p>
        : <DataTable wrap={false} rows={rows} columns={[
          ...columns,
          { h: 'Actions', hidden: true, cell: 'actions', style: { textAlign: 'right', whiteSpace: 'nowrap' }, v: r => (actions || (canWrite || canDelete) && !frozen) && <>
            {actions?.(r, load, rows)}
            {canWrite && !frozen && <button className="btn ghost small" onClick={() => open(r)}>Edit</button>}{' '}
            {canDelete && !frozen && <button className="btn ghost small danger" onClick={() => remove(r)} aria-label="Delete">×</button>}</> },
        ]} />}
    </div>
  )
}
