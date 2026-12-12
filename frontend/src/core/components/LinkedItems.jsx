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
      <h3 className="card-title tight">Éléments liés ({items.length})</h3>
      {hint && <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 10 }}>{hint}</p>}
      {error && <Notice tone="error">{error}</Notice>}
      {items.length === 0 && <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 12 }}>Aucun élément lié pour l'instant.</p>}
      {items.length > 0 && (
        <DataTable wrap={false} style={{ marginBottom: 12 }} rows={items} rowKey={l => l.linkId} columns={[
          { h: 'Type', v: l => ITEM_TYPES[l.type]?.label ?? l.type },
          // PER-08 : un enregistrement d'un autre périmètre est signalé, ni ouvert ni délié.
          { h: 'Référence', cell: 'ref', v: l => l.hidden ? null : <Link to={hrefOf(l.type, l.id)}><b>{l.reference}</b></Link> },
          { h: 'Titre', cell: 'title', v: l => <span style={l.hidden ? { color: 'var(--text-secondary)', fontStyle: 'italic' } : undefined}>{l.title}</span> },
          { h: 'Statut', cell: 'status', v: l => l.status && <StatusBadge status={l.status} /> },
          { h: 'Retirer', hidden: true, cell: 'actions', style: { textAlign: 'right' },
            v: l => !l.hidden && <button className="btn ghost small danger" onClick={() => remove(l.linkId)} title="Retirer le lien" aria-label={`Retirer le lien vers ${l.reference}`}>×</button> },
        ]} />
      )}
      <div style={{ display: 'flex', gap: 10 }}>
        <label htmlFor={`lier-${type}-${id}`} className="sr-only">Référence de l'enregistrement à lier</label>
        <input id={`lier-${type}-${id}`} style={{ maxWidth: 260 }} value={reference} onChange={e => setReference(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && reference && add()} placeholder="Référence, ex. PRB-2026-0001" />
        <button className="btn ghost" onClick={add} disabled={!reference}>Lier</button>
      </div>
    </div>
  )
}
