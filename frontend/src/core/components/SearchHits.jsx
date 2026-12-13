import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../api'
import { ITEM_TYPES, hrefOf } from '../itemTypes'

/** Comment l'élément a été trouvé : par les mots (lexical), par le sens (vectoriel), ou les deux. */
function How({ hit }) {
  // Dit en clair pourquoi le résultat est proposé : il contient les mots cherchés, il parle du même sujet, ou les deux.
  const label = hit.lexical && hit.semantic ? 'same words, same topic' : hit.lexical ? 'same words' : 'same topic'
  return <span className="muted small" title="Match found by the words of the text, by closeness of meaning, or both">{label}</span>
}

/** RAG-09 : relier en un clic l'article ou le problème retenu à l'enregistrement d'origine. */
function LinkButton({ from, hit }) {
  const [state, setState] = useState(null)   // null, 'ok', message d'erreur
  const link = () => api.links.create({ fromType: from.type, fromId: from.id, toReference: hit.reference })
    .then(() => setState('ok')).catch(e => setState(/already exists/.test(e.message) ? 'ok' : e.message))
  if (state === 'ok') return <span className="badge t-done">Linked</span>
  return <>
    <button className="btn ghost small" onClick={link}>Link</button>
    {state && <span className="error-inline small"> {state}</span>}
  </>
}

/**
 * Résultats de la recherche hybride : type, référence, titre, extrait. `linkFrom` ({ type, id }) :
 * un bouton « Relier » sur les articles et les problèmes (RAG-09).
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
          <p className="small" style={{ whiteSpace: 'pre-line', margin: '4px 0 0' }}>{h.snippet}</p>
        </li>
      ))}
    </ul>
  )
}
