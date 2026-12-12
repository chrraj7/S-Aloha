import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import SearchHits from './SearchHits'

/**
 * Cas similaires (RAG-06) : articles publiés, problèmes et incidents résolus
 * proches de cet enregistrement — pour ne pas réinventer une solution déjà
 * trouvée. Échec silencieux : la fiche reste utilisable sans la recherche.
 */
export default function SimilarCases({ type, id, refreshKey, linkable = type === 'incident' }) {
  const [hits, setHits] = useState(null)
  useEffect(() => { api.search.similar(type, id).then(setHits).catch(() => setHits([])) }, [type, id, refreshKey])
  return (
    <div className="card" style={{ marginTop: 16 }}>
      <h3 style={{ marginBottom: 4 }}>Similar cases</h3>
      <p className="muted small" style={{ marginBottom: 10 }}>Published solutions, known errors and resolved incidents close to this one.</p>
      {hits === null ? <p className="muted small">Searching…</p>
        : <SearchHits hits={hits} empty="No similar case in the knowledge base." linkFrom={linkable ? { type, id } : null} />}
    </div>
  )
}
