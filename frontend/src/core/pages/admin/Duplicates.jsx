import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../fields'
import { ITEM_TYPES, hrefOf } from '../../itemTypes'
import DeleteDialog from '../../components/DeleteDialog'
import Loading from '../../components/Loading'
import EmptyState from '../../components/EmptyState'

/** Un enregistrement d'une paire : référence, titre, statut, ce qu'il porte. */
function SideCard({ type, side }) {
  return (
    <div className="dup-side">
      <Link to={hrefOf(type, side.id)}><b>{side.reference}</b></Link> <span className="muted small">{side.status}</span>
      <p className="dup-title">{side.title}</p>
      <p className="muted small">Created on {dateFr(side.createdAt)} · {side.links} lien(s) · {side.comments} comment(s)</p>
    </div>
  )
}

/**
 * Administration → Nettoyage des doublons (ADM-40 à ADM-43) : paires probables, fusion dans
 * l'enregistrement conservé (liens et commentaires reportés), ou « pas un doublon ».
 */
export default function Duplicates() {
  const [pairs, setPairs] = useState(null)
  const [merging, setMerging] = useState(null)   // { pair, keep, remove }
  const [error, setError] = useState('')
  const [msg, setMsg] = useState('')
  const load = () => api.admin.duplicates().then(p => { setPairs(p); setError('') }).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const dismiss = p => api.admin.dismissDuplicate({ type: p.type, firstId: p.first.id, secondId: p.second.id })
    .then(() => { setMsg(`Pair ${p.first.reference} / ${p.second.reference} dismissed.`); load() }).catch(e => setError(e.message))
  const merge = () => api.admin.mergeDuplicate({ type: merging.pair.type, keepId: merging.keep.id, removeId: merging.remove.id })
    .then(r => { setMsg(`${merging.remove.reference} merged into ${merging.keep.reference}: ${r.linksMoved} lien(s), ${r.commentsMoved} comment(s) carried over.`); setMerging(null); load() })

  return (
    <>
      <h1 className="page-title">Duplicate clean-up</h1>
      <p className="page-sub">Records of the same practice and the same perimeter, with an identical title (case, accents and punctuation ignored), created at most 7 days apart.</p>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <div className="notice ok" role="status">{msg}</div>}
      {!pairs && !error && <Loading label="Looking for duplicates…" lines={4} />}
      {pairs?.length === 0 && (
        <EmptyState title="No probable duplicate">Incidents, requests, problems, changes, articles and improvements are examined.</EmptyState>
      )}
      {pairs?.map(p => (
        <section className="card dup-pair" key={`${p.type}-${p.first.id}-${p.second.id}`} aria-label={`Probable duplicate ${p.first.reference} and ${p.second.reference}`}>
          <h3 className="card-title">{ITEM_TYPES[p.type]?.label ?? p.type}</h3>
          <div className="row2 stack-mobile">
            <SideCard type={p.type} side={p.first} />
            <SideCard type={p.type} side={p.second} />
          </div>
          <div className="actions gap-above-md">
            <button className="btn" onClick={() => setMerging({ pair: p, keep: p.first, remove: p.second })}>Keep {p.first.reference}</button>
            <button className="btn" onClick={() => setMerging({ pair: p, keep: p.second, remove: p.first })}>Keep {p.second.reference}</button>
            <button className="btn ghost push-right" onClick={() => dismiss(p)}>Not a duplicate</button>
          </div>
        </section>
      ))}
      {merging && (
        <DeleteDialog
          heading={<>Merge <b>{merging.remove.reference}</b> in <b>{merging.keep.reference}</b> ?</>}
          title={merging.keep.title}
          impactsLabel={`Carried over to ${merging.keep.reference}:`}
          impacts={[{ label: 'lien(s)', count: merging.remove.links }, { label: 'comment(s)', count: merging.remove.comments }].filter(i => i.count > 0)}
          note={`${merging.remove.reference} is then deleted.`}
          confirmLabel="Merge"
          footnote="The merge is permanent; it is traced in the audit log of both references."
          onConfirm={merge} onClose={() => setMerging(null)} />
      )}
    </>
  )
}
