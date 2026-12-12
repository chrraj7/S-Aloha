import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { ITEM_TYPES, hrefOf } from '../itemTypes'
import Notice from './Notice'
import DataTable from './DataTable'
import StatusBadge from './StatusBadge'

/**
 * Enregistrements reliés à (type, id), tous processus confondus, et ajout
 * d'un lien par référence (INC-…, PRB-…, CHG-…). `hint` suggère les liens
 * attendus par le processus.
 */
export default function LinkedItems({ type, id, hint, refreshKey }) {
  const [items, setItems] = useState([])
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')

  const load = () => api.links.list(type, id).then(setItems).catch(e => setError(e.message))
  useEffect(() => { load() }, [type, id, refreshKey])

  const add = () => api.links.create({ fromType: type, fromId: Number(id), toReference: reference })
    .then(() => { setReference(''); setError(''); load() })
    .catch(e => setError(e.message))
  const remove = (linkId) => api.links.remove(linkId).then(load).catch(e => setError(e.message))

  return (
    <div className="card">
      <h3 className="card-title tight">Linked items ({items.length})</h3>
      {hint && <p className="card-hint">{hint}</p>}
      {error && <Notice tone="error">{error}</Notice>}
      {items.length === 0 && <p className="secondary small tab-intro">No linked item yet.</p>}
      {items.length > 0 && (
        <DataTable wrap={false} className="links-table" rows={items} rowKey={l => l.linkId} columns={[
          { h: 'Type', v: l => ITEM_TYPES[l.type]?.label ?? l.type },
          // PER-08 : un enregistrement d'un autre périmètre est signalé, ni ouvert ni délié.
          { h: 'Reference', cell: 'ref', v: l => l.hidden ? null : <Link to={hrefOf(l.type, l.id)}><b>{l.reference}</b></Link> },
          { h: 'Title', cell: 'title', v: l => <span className={l.hidden ? 'secondary other-perimeter' : undefined}>{l.title}</span> },
          { h: 'Status', cell: 'status', v: l => l.status && <StatusBadge status={l.status} /> },
          { h: 'Remove', hidden: true, cell: 'actions', style: { textAlign: 'right' },
            v: l => !l.hidden && <button className="btn ghost small danger" onClick={() => remove(l.linkId)} title="Remove the link" aria-label={`Remove the link to ${l.reference}`}>×</button> },
        ]} />
      )}
      <div className="links-add">
        <label htmlFor={`lier-${type}-${id}`} className="sr-only">Reference of the record to link</label>
        <input id={`lier-${type}-${id}`} className="links-ref" value={reference} onChange={e => setReference(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && reference && add()} placeholder="Reference, e.g. PRB-2026-0001" />
        <button className="btn ghost" onClick={add} disabled={!reference}>Link</button>
      </div>
    </div>
  )
}
