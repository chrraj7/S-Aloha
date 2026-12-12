import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import { dateTimeFr } from '../fields'
import { ITEM_TYPES } from '../itemTypes'
import Notice from '../components/Notice'
import Loading from '../components/Loading'
import DataTable from '../components/DataTable'

/**
 * Administration → Index de recherche (RAG-08, Admin) : état de l'index et
 * du service d'embeddings, reconstruction complète.
 */
export default function SearchIndexAdmin() {
  const [s, setS] = useState(null)
  const [error, setError] = useState('')
  const [msg, setMsg] = useState('')
  const load = () => api.search.status().then(setS).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const reindex = () => api.search.reindex().then(r => { setMsg(r.message); setTimeout(load, 3000) }).catch(e => setError(e.message))

  if (!s) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const e = s.embeddings
  return (
    <>
      <h1 className="page-title">Search index</h1>
      {/* Constat 81 : l'introduction en langage d'utilisateur ; le détail technique est dans l'exploitation. */}
      <p className="page-sub">Search finds both the words typed and the texts with the same meaning (model {e.model}); both result lists are merged into one.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className={'notice ' + (e.reachable ? 'ok' : 'warn')}>
        <div>
          <b>{!e.enabled ? 'Embeddings service not configured' : e.reachable ? 'Service d\'embeddings joignable' : 'Embeddings service unreachable'}</b>
          <div className="small">{e.reachable
            ? `${s.vectors} vectorised passage(s), compared in PostgreSQL (pgvector).`
            : 'Search works by keywords only; missing vectors will be computed when the service is back.'}</div>
        </div>
      </div>
      <DataTable wrap={false} className="gap-below" rows={s.sources} rowKey={x => x.type} empty="Empty index." columns={[
        { h: 'Source', v: x => ITEM_TYPES[x.type]?.label ?? x.type },
        { h: 'Records', v: x => x.records },
        { h: 'Passages', v: x => x.passages },
        { h: 'With vector', v: x => x.withVector },
      ]} />
      <p className="muted small gap-below-md">Last indexing: {dateTimeFr(s.lastIndexedAt)}. The index updates itself at every save; the full rebuild is for after a database restore or a model change.</p>
      <button className="btn ghost" onClick={reindex}>Rebuild the index</button>
      {msg && <p className="small gap-above-sm">{msg}</p>}
    </>
  )
}
