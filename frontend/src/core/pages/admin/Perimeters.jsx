import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'
import DataTable from '../../components/DataTable'

/**
 * Administration › Perimeters (PER-01, ADR-0014): list of perimeters — deleted ones
 * included, greyed out and restorable —, creation. The record page carries the rest.
 */
export default function Perimeters() {
  const fid = useId() // labels tied to their fields (accessibility)
  const [list, setList] = useState(null)
  const [error, setError] = useState('')
  const [f, setF] = useState({ name: '', description: '' })
  const load = () => api.perimeters.list().then(setList).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const create = () => api.perimeters.create(f)
    .then(() => { setF({ name: '', description: '' }); setError(''); load() })
    .catch(e => setError(e.message))
  const restore = (id) => api.perimeters.restore(id).then(load).catch(e => setError(e.message))

  return (
    <>
      <h1 className="page-title">Perimeters</h1>
      <p className="page-sub">
        Departments, sites or entities: everyone sees and decides within their perimeters. An account without an assignment keeps its AD role on “Organisation”.
      </p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="card gap-below-lg">
        <h3 className="card-title">New perimeter</h3>
        <div className="row2">
          <div className="field"><label htmlFor={fid + '-1'}>Name *</label>
            <input id={fid + '-1'} value={f.name} onChange={e => setF({ ...f, name: e.target.value })} placeholder="E.g.: Toamasina plant" /></div>
          <div className="field"><label htmlFor={fid + '-2'}>Description</label>
            <input id={fid + '-2'} value={f.description} onChange={e => setF({ ...f, description: e.target.value })} placeholder="E.g.: production site" /></div>
        </div>
        <button className="btn" onClick={create} disabled={!f.name.trim()}>Create</button>
      </div>

      {!list ? <Loading /> : (
        <DataTable wrap={false} rows={list} rowClass={p => (p.deletedAt ? 'is-removed' : undefined)} columns={[
          { h: 'Perimeter', v: p => <Link to={'/admin/perimeters/' + p.id}><b>{p.name}</b></Link> },
          { h: 'Description', v: p => p.description },
          { h: 'Assignments', v: p => p.assignments },
          { h: 'State', cell: 'status', v: p => p.deletedAt
            ? <span className="badge t-closed">Deleted on {dateFr(p.deletedAt)}</span> : <span className="badge t-done">In service</span> },
          { h: 'Actions', hidden: true, cell: 'actions', style: { textAlign: 'right' },
            v: p => p.deletedAt && <button className="btn ghost small" onClick={() => restore(p.id)}>Restore</button> },
        ]} />
      )}
    </>
  )
}
