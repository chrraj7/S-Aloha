import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { ITEM_TYPES, hrefOf } from '../itemTypes'
import Notice from './Notice'
import { confirmAction } from './ConfirmDialog'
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
  // #943 : le retrait d'un lien se confirme, l'élément nommé.
  const remove = (l) => confirmAction({ title: `Retirer le lien vers ${l.reference} « ${l.title} » ?`,
    body: 'L’élément lié reste tel quel ; seul le lien est retiré.', confirmLabel: 'Retirer', danger: true })
    .then(ok => ok && api.links.remove(l.linkId).then(load).catch(e => setError(e.message)))

  return (
    <div className="card">
      <h3 className="card-title tight">Éléments liés ({items.length})</h3>
      {hint && <p className="card-hint">{hint}</p>}
      {error && <Notice tone="error">{error}</Notice>}
      {items.length === 0 && <p className="secondary small tab-intro">Aucun élément lié pour l'instant.</p>}
      {items.length > 0 && (
        <DataTable wrap={false} className="links-table" rows={items} rowKey={l => l.linkId} columns={[
          { h: 'Type', v: l => ITEM_TYPES[l.type]?.label ?? l.type },
          // PER-08 : un enregistrement d'un autre périmètre est signalé, ni ouvert ni délié.
          { h: 'Référence', cell: 'ref', v: l => l.hidden ? null : <Link to={hrefOf(l.type, l.id)}><b>{l.reference}</b></Link> },
          { h: 'Titre', cell: 'title', v: l => <span className={l.hidden ? 'secondary other-perimeter' : undefined}>{l.title}</span> },
          { h: 'Statut', cell: 'status', v: l => l.status && <StatusBadge status={l.status} /> },
          { h: 'Retirer', hidden: true, cell: 'actions', style: { textAlign: 'right' },
            v: l => !l.hidden && <button className="btn ghost small danger" onClick={() => remove(l)} title="Retirer le lien" aria-label={`Retirer le lien vers ${l.reference}`}>×</button> },
        ]} />
      )}
      <div className="links-add">
        <label htmlFor={`lier-${type}-${id}`} className="sr-only">Référence de l'enregistrement à lier</label>
        <input id={`lier-${type}-${id}`} className="links-ref" value={reference} onChange={e => setReference(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && reference && add()} placeholder="Référence, ex. PRB-2026-0001" />
        <button className="btn ghost" onClick={add} disabled={!reference}>Lier</button>
      </div>
    </div>
  )
}
