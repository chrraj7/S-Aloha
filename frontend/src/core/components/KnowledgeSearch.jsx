import React, { useId, useState } from 'react'
import { api } from '../../api'
import SearchHits from './SearchHits'
import Notice from './Notice'

/**
 * « Chercher d'abord » (KB-04, RAG-05) : une seule question interroge les
 * articles publiés, les erreurs connues et problèmes résolus, et les incidents
 * résolus — par les mots et par le sens.
 */
export default function KnowledgeSearch() {
  const id = useId()
  const [q, setQ] = useState('')
  const [hits, setHits] = useState(null)
  const [error, setError] = useState('')
  const run = (e) => {
    e.preventDefault()
    if (!q.trim()) { setHits(null); return }
    setError('')
    api.search.query(q.trim()).then(setHits).catch(err => setError(err.message))
  }
  return (
    <form className="card knowledge-search" onSubmit={run} role="search" aria-label="Search the knowledge base">
      <h3 className="heading-tight">Search first</h3>
      <p className="muted small para-gap">
        Describe the symptom in your own words: the search covers published articles, known errors and resolved incidents.</p>
      <label htmlFor={id}>Describe the symptom</label>
      <div className="knowledge-search-row">
        <input id={id} value={q} onChange={e => setQ(e.target.value)} placeholder="E.g.: emails take a long time to arrive on Mondays" />
        <button className="btn" type="submit" disabled={!q.trim()}>Find</button>
      </div>
      {error && <Notice tone="error" className="knowledge-search-error">{error}</Notice>}
      {hits && <div className="knowledge-search-hits"><SearchHits hits={hits} empty="No result: try other words, or create the missing article." /></div>}
    </form>
  )
}
