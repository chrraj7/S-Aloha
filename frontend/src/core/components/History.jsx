import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import { dateTimeFr } from '../fields'
import Notice from './Notice'
import DataTable from './DataTable'
import FilterField from './FilterField'
import Pager from './Pager'

const SAISIE = 'Saisie'
const PAGE_SIZE = 100
const isDate = v => typeof v === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(v)
/** Valeur d'une trace : « — » si vide, une date technique à l'heure de l'organisation. */
export const show = v => (v == null || v === '' ? '—' : isDate(v) ? dateTimeFr(v) : v)

/** Valeur abrégée dans le tableau, entière au survol. */
function Value({ v }) {
  const text = show(v)
  return <span title={text.length > 120 ? text : undefined}>{text.length > 120 ? text.slice(0, 119) + '…' : text}</span>
}

function Detail({ e, labels }) {
  const label = f => labels[f] ?? f
  switch (e.action) {
    case 'Création':
      return <>{e.field ? <b>{e.field}</b> : <>Statut initial : <b>{show(e.newValue)}</b></>}</>
    case 'Suppression':
      return <>{e.field ? <b>{e.field}</b> : <>Statut : {show(e.oldValue)}</>}</>
    case 'Lien ajouté':
      return <>{e.field && <>{e.field} </>}<b>{show(e.newValue)}</b></>
    case 'Lien retiré':
      return <>{e.field && <>{e.field} </>}<s>{show(e.oldValue)}</s></>
    // ADM-41, CMA-05 : la fusion d'un doublon, décrite d'une phrase.
    case 'Fusion':
      return <>{show(e.newValue)}</>
    default:
      return (
        <>
          {e.field === 'status' ? 'Statut' : label(e.field)} : <Value v={e.oldValue} /> → <b><Value v={e.newValue} /></b>
          {e.reason && <div className="secondary small">Motif : {e.reason}</div>}
        </>
      )
  }
}

/**
 * Historique d'un enregistrement (SOC-20) : journal d'audit, du plus récent au
 * plus ancien. `labels` traduit les noms de champs de l'API en libellés.
 */
export default function History({ type, id, labels = {}, refreshKey }) {
  const [entries, setEntries] = useState(null)
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [error, setError] = useState('')
  const [origin, setOrigin] = useState('')
  const [origins, setOrigins] = useState([])
  // Une autre fiche : première page, toutes origines.
  useEffect(() => { setPage(1); setOrigin('') }, [type, id])
  useEffect(() => {
    let live = true
    api.audit.page(type, id, { page, size: PAGE_SIZE, origin }).then(res => {
      if (!live) return
      setEntries(res.items)
      setTotal(res.total)
      setError('')
    }).catch(e => { if (live) setError(e.message) })
    return () => { live = false }
  }, [type, id, page, origin, refreshKey])
  // OPT-08 : une modification qui applique une proposition porte son origine ; le filtre porte sur tout
  // l'historique, pas sur la page affichée, et n'apparaît que s'il en compte plusieurs.
  useEffect(() => {
    let live = true
    api.audit.origins(type, id).then(list => { if (live) setOrigins(list) }).catch(() => { if (live) setOrigins([]) })
    return () => { live = false }
  }, [type, id, refreshKey])
  return (
    <div className="card">
      <h3 className="card-title">Historique</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {entries?.length === 0 && <p className="secondary small">Aucune entrée au journal.</p>}
      {origins.length > 1 && (
        <div className="registry-toolbar">
          <FilterField label="Origine" width={240}>
            <select value={origin} onChange={e => { setOrigin(e.target.value); setPage(1) }}>
              <option value="">Toutes les origines</option>
              {origins.map(o => <option key={o}>{o}</option>)}
            </select>
          </FilterField>
        </div>
      )}
      {entries?.length > 0 && (
        <>
          <DataTable wrap={false} rows={entries} columns={[
            { h: 'Date', cell: 'ref', style: { whiteSpace: 'nowrap' }, v: e => dateTimeFr(e.at) },
            { h: 'Auteur', cell: 'status', v: e => e.authorDisplayName },
            { h: 'Action', cell: 'title', v: e => <>{e.action === 'Transition forcée' ? <span className="badge t-bad">{e.action}</span> : e.action}
              {e.origin && e.origin !== SAISIE && <div><span className="badge t-progress">{e.origin}</span></div>}</> },
            { h: 'Détail', cell: 'wide', v: e => <Detail e={e} labels={labels} /> },
          ]} />
          <Pager page={page} size={PAGE_SIZE} total={total} onPage={setPage} label="Pages de l’historique" />
        </>
      )}
    </div>
  )
}

/** Libellés des champs d'une configuration de module (`config.fields`). */
export const labelsOf = fields => Object.fromEntries(fields.filter(f => f.type !== 'heading').flatMap(f =>
  [[f.key, f.label], ...(f.nameKey ? [[f.nameKey, f.label]] : [])]))
