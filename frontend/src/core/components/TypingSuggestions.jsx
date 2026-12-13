import React, { useEffect, useState } from 'react'
import { api } from '../../api'
import SearchHits from './SearchHits'

/**
 * RAG-11: similar cases as soon as the title of an incident or a request is typed — a
 * published solution or an already resolved incident sometimes avoids creating the record.
 * Request after a short typing pause; silent failure.
 */
export default function TypingSuggestions({ text, delay = 400 }) {
  const [hits, setHits] = useState([])
  const query = (text ?? '').trim()
  useEffect(() => {
    if (query.length < 4) { setHits([]); return }
    const timer = setTimeout(() => {
      Promise.resolve().then(() => api.search.query(query)).then(h => setHits(h.slice(0, 5))).catch(() => setHits([]))
    }, delay)
    return () => clearTimeout(timer)
  }, [query, delay])
  if (hits.length === 0) return null
  return (
    <div className="card suggestions typing-card" aria-label="Similar cases">
      <p className="small typing-lead"><b>Seen before?</b> Close cases exist: a solution may be there.</p>
      <SearchHits hits={hits} />
    </div>
  )
}
