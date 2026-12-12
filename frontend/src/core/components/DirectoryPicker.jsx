import React, { useState } from 'react'
import { AssigneeIcon } from './icons'
import { api } from '../../api'

/** Recherche en direct dans l'annuaire AD ; `onPick` reçoit { type, id, displayName }. */
export default function DirectoryPicker({ onPick, placeholder = 'Tapez au moins 2 caractères…', disabled, id, label = 'Rechercher dans l’annuaire' }) {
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
      {/* Sans `id`, aucun `<label>` ne nomme le champ : `label` le fait. */}
      <input id={id} aria-label={id ? undefined : label} value={q} onChange={e => search(e.target.value)} placeholder={placeholder} disabled={disabled} />
      {results.length > 0 && (
        <div className="raci-results">
          {results.map(r => (
            <div key={r.type + r.id} onClick={() => pick(r)}>
              <AssigneeIcon type={r.type} /> {r.displayName} <span style={{ color: 'var(--text-secondary)' }}>({r.id})</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
