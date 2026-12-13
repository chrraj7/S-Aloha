import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { ITEM_TYPES, hrefOf } from '../itemTypes'

/** How the item was found: by the words (lexical), by the meaning (vector), or both. */
function How({ hit }) {
  // Says plainly why the result is offered: it contains the searched words, it is about the same subject, or both.
  const label = hit.lexical && hit.semantic ? 'same words, same topic' : hit.lexical ? 'same words' : 'same topic'
  return <span className="muted small" title="Match found by the words of the text, by closeness of meaning, or both">{label}</span>
}

/** RAG-09: link in one click the chosen article or problem to the originating record. */
function LinkButton({ from, hit }) {
  const [state, setState] = useState(null)   // null, 'ok', error message
  const link = () => api.links.create({ fromType: from.type, fromId: from.id, toReference: hit.reference })
    .then(() => setState('ok')).catch(e => setState(/already exists/.test(e.message) ? 'ok' : e.message))
  if (state === 'ok') return <span className="badge t-done">Linked</span>
  return <>
    <button className="btn ghost small" onClick={link}>Link</button>
    {state && <span className="error-inline small"> {state}</span>}
  </>
}

/**
 * Hybrid search results: type, reference, title, excerpt. `linkFrom` ({ type, id }):
 * a "Link" button on articles and problems (RAG-09).
 */
export default function SearchHits({ hits, empty = 'No result.', linkFrom }) {
  if (hits.length === 0) return <p className="muted small">{empty}</p>
  return (
    <ul className="search-hits">
      {hits.map(h => (
        <li key={h.type + h.id}>
          <div>
            <span className="badge t-closed">{ITEM_TYPES[h.type]?.label ?? h.type}</span>{' '}
            <Link to={hrefOf(h.type, h.id)}><b>{h.reference}</b> {h.title}</Link>{' '}
            <span className="muted small">· {h.status} · </span><How hit={h} />
            {linkFrom && ['article', 'problem'].includes(h.type) && <> <LinkButton from={linkFrom} hit={h} /></>}
          </div>
          <p className="small hit-snippet">{h.snippet}</p>
        </li>
      ))}
    </ul>
  )
}
