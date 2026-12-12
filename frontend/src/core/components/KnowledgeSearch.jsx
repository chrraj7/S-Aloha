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
    <form className="card knowledge-search" onSubmit={run} role="search" aria-label="Chercher dans les connaissances">
      <h3 className="heading-tight">Chercher d'abord</h3>
      <p className="muted small para-gap">
        Décrivez le symptôme avec vos mots : la recherche couvre les articles publiés, les erreurs connues et les incidents résolus.</p>
      <label htmlFor={id}>Décrivez le symptôme</label>
      <div className="knowledge-search-row">
        <input id={id} value={q} onChange={e => setQ(e.target.value)} placeholder="Ex. : les courriels mettent du temps à arriver le lundi" />
        <button className="btn" type="submit" disabled={!q.trim()}>Chercher</button>
      </div>
      {error && <Notice tone="error" className="knowledge-search-error">{error}</Notice>}
      {hits && <div className="knowledge-search-hits"><SearchHits hits={hits} empty="Aucun résultat : essayez d'autres mots, ou créez l'article qui manque." /></div>}
    </form>
  )
}
