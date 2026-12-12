import React, { useEffect, useId, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '../../../api'
import DirectoryPicker from '../../components/DirectoryPicker'
import { dateFr } from '../../fields'
import Notice from '../../components/Notice'
import { confirmAction } from '../../components/ConfirmDialog'
import Loading from '../../components/Loading'
import DataTable from '../../components/DataTable'
import { AssigneeIcon } from '../../components/icons'
import { roleLabel } from '../../roles'

/**
 * Fiche d'un périmètre (PER-01, PER-02, PER-12) : nom et description, enregistrements
 * rattachés par pratique, affectations d'utilisateurs ou de groupes AD (Manager ou
 * User), suppression douce, restauration, suppression définitive si rien n'y est rattaché.
 */
export default function PerimeterDetail() {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const { id } = useParams()
  const nav = useNavigate()
  const [p, setP] = useState(null)
  const [f, setF] = useState(null)
  const [role, setRole] = useState('User')
  const [msg, setMsg] = useState(null)
  const load = () => api.perimeters.get(id)
    .then(x => { setP(x); setF({ name: x.name, description: x.description }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [id])
  if (!p) return msg ? <Notice tone="error">{msg.text}</Notice> : <Loading />

  const act = (call, ok, after = load) => call.then(r => { setMsg(ok && { ok: true, text: ok }); after(r) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const assign = (entry) => act(api.perimeters.assign(p.id,
    { principalType: entry.type, principalId: entry.id, principalDisplayName: entry.displayName, role }), null)
  const total = p.counts.reduce((n, c) => n + c.count, 0)
  const purge = () => confirmAction({ title: `Permanently delete the perimeter “${p.name}”?`, confirmLabel: 'Delete permanently', danger: true })
    .then(ok => ok && act(api.perimeters.purge(p.id), null, () => nav('/admin/perimeters')))

  return (
    <>
      <p className="page-back"><Link to="/admin/perimeters">← Perimeters</Link></p>
      <h1 className="page-title">{p.name}</h1>
      <p className="page-sub">
        {p.deletedAt ? `Deleted on ${dateFr(p.deletedAt)} by ${p.deletedBy}` : 'In service'}
        {' · '}Created on {dateFr(p.createdAt)}{p.isDefault && ' · default perimeter'}
      </p>
      <Notice msg={msg} />

      <div className="card gap-below">
        <div className="row2">
          <div className="field"><label htmlFor={fid + '-1'}>Name</label>
            <input id={fid + '-1'} value={f.name} onChange={e => setF({ ...f, name: e.target.value })} /></div>
          <div className="field"><label htmlFor={fid + '-2'}>Description</label>
            <input id={fid + '-2'} value={f.description} onChange={e => setF({ ...f, description: e.target.value })} /></div>
        </div>
        <div className="perimeter-actions">
          <button className="btn" onClick={() => act(api.perimeters.update(p.id, f), 'Perimeter saved.')} disabled={!f.name.trim()}>Save</button>
          {!p.isDefault && (p.deletedAt
            ? <>
              <button className="btn ghost" onClick={() => act(api.perimeters.restore(p.id), 'Perimeter restored.')}>Restore</button>
              <button className="btn danger push-right" onClick={purge}
                disabled={total > 0 || p.assignments.length > 0}
                title={total > 0 || p.assignments.length > 0 ? 'Records or assignments are still attached to it' : undefined}>
                Delete permanently</button>
            </>
            : <button className="btn ghost push-right"
                onClick={() => act(api.perimeters.remove(p.id), 'Perimeter deleted: it leaves the selectors, its records remain.')}>
                Delete</button>)}
        </div>
      </div>

      <div className="card gap-below">
        <h3 className="card-title">Attached records ({total})</h3>
        <DataTable wrap={false} cards={false} headless rows={p.counts} rowKey={c => c.practice} columns={[
          { h: 'Practice', v: c => c.practice },
          { h: 'Records', style: { textAlign: 'right' }, v: c => c.count },
        ]} />
      </div>

      <div className="card">
        <h3 className="card-title tight">Affectations ({p.assignments.length})</h3>
        <p className="card-hint">
          An AD user or group, Manager (manager decisions) or User. The role per perimeter overrides the AD role; the administrator has a global scope and is not assigned.</p>
        {p.assignments.length > 0 && (
          <DataTable wrap={false} className="perimeter-assignments" rows={p.assignments} columns={[
            { h: 'User or group', v: a => <><AssigneeIcon type={a.principalType} /> {a.principalDisplayName} <span className="muted">({a.principalId})</span></> },
            { h: 'Role', cell: 'status', v: a => <span className={'badge ' + (a.role === 'Manager' ? 't-progress' : 't-new')}>{roleLabel(a.role)}</span> },
            { h: 'Remove', hidden: true, cell: 'actions', style: { textAlign: 'right' }, v: a => (
              <button className="btn ghost small danger" title="Remove the assignment" aria-label={`Remove the assignment of ${a.principalDisplayName}`}
                onClick={() => act(api.perimeters.unassign(a.id), null)}>×</button>) },
          ]} />
        )}
        {!p.deletedAt && (
          <div className="perimeter-assign">
            <select className="perimeter-role" value={role} onChange={e => setRole(e.target.value)} aria-label="Assignment role">
              <option value="User">{roleLabel('User')}</option><option value="Manager">{roleLabel('Manager')}</option>
            </select>
            <div className="perimeter-picker">
              <DirectoryPicker onPick={assign} label="Assign a user or a group from the directory" placeholder="Name or account, at least 2 characters" />
            </div>
          </div>
        )}
      </div>
    </>
  )
}
