import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'
import DataTable from '../../components/DataTable'

/**
 * Administration › Périmètres (PER-01, ADR-0014) : liste des périmètres — supprimés
 * compris, grisés et restaurables —, création. La fiche porte le reste.
 */
export default function Perimeters() {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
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
      <h1 className="page-title">Périmètres</h1>
      <p className="page-sub">
        Directions, sites ou entités : chacun voit et décide dans ses périmètres. Un compte sans affectation garde son
        rôle AD sur « Organisation ».
      </p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="card" style={{ marginBottom: 20 }}>
        <h3 className="card-title">Nouveau périmètre</h3>
        <div className="row2">
          <div className="field"><label htmlFor={fid + '-1'}>Nom *</label>
            <input id={fid + '-1'} value={f.name} onChange={e => setF({ ...f, name: e.target.value })} placeholder="Ex. : Usine de Toamasina" /></div>
          <div className="field"><label htmlFor={fid + '-2'}>Description</label>
            <input id={fid + '-2'} value={f.description} onChange={e => setF({ ...f, description: e.target.value })} placeholder="Ex. : site de production" /></div>
        </div>
        <button className="btn" onClick={create} disabled={!f.name.trim()}>Créer</button>
      </div>

      {!list ? <Loading /> : (
        <DataTable wrap={false} rows={list} rowStyle={p => (p.deletedAt ? { opacity: 0.55 } : undefined)} columns={[
          { h: 'Périmètre', v: p => <Link to={'/admin/perimeters/' + p.id}><b>{p.name}</b></Link> },
          { h: 'Description', v: p => p.description },
          { h: 'Affectations', v: p => p.assignments },
          { h: 'État', cell: 'status', v: p => p.deletedAt
            ? <span className="badge t-closed">Supprimé le {dateFr(p.deletedAt)}</span> : <span className="badge t-done">En service</span> },
          { h: 'Actions', hidden: true, cell: 'actions', style: { textAlign: 'right' },
            v: p => p.deletedAt && <button className="btn ghost small" onClick={() => restore(p.id)}>Restaurer</button> },
        ]} />
      )}
    </>
  )
}
