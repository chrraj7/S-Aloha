import React, { useState } from 'react'
import { AssigneeIcon } from './icons'
import { api } from '../../api'

/** Live search in the AD directory; `onPick` receives { type, id, displayName }. */
export default function DirectoryPicker({ onPick, placeholder = 'Type at least 2 characters…', disabled, id, label = 'Search the directory' }) {
  const [q, setQ] = useState('')
  const [results, setResults] = useState([])

  const search = async (text) => {
    setQ(text)
    if (text.length < 2) { setResults([]); return }
    try { setResults(await api.directory.search(text)) } catch { setResults([]) }
  }

  const pick = (entry) => { onPick(entry); setQ(''); setResults([]) }

  return (
    <div className="raci-pick">
      {/* Without `id`, no `<label>` names the field: `label` does it. */}
      <input id={id} aria-label={id ? undefined : label} value={q} onChange={e => search(e.target.value)} placeholder={placeholder} disabled={disabled} />
      {results.length > 0 && (
        <div className="raci-results">
          {results.map(r => (
            <div key={r.type + r.id} onClick={() => pick(r)}>
              <AssigneeIcon type={r.type} /> {r.displayName} <span className="secondary">({r.id})</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
