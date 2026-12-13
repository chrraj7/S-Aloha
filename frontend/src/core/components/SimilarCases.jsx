import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import SearchHits from './SearchHits'

/**
 * Similar cases (RAG-06): published articles, resolved problems and incidents
 * close to this record — so as not to reinvent a solution already
 * found. Silent failure: the record stays usable without the search.
 */
export default function SimilarCases({ type, id, refreshKey, linkable = type === 'incident' }) {
  const [hits, setHits] = useState(null)
  useEffect(() => { api.search.similar(type, id).then(setHits).catch(() => setHits([])) }, [type, id, refreshKey])
  return (
    <div className="card gap-above">
      <h3 className="heading-tight">Similar cases</h3>
      <p className="muted small para-gap">Published solutions, known errors and resolved incidents close to this one.</p>
      {hits === null ? <p className="muted small">Searching…</p>
        : <SearchHits hits={hits} empty="No similar case in the knowledge base." linkFrom={linkable ? { type, id } : null} />}
    </div>
  )
}
