import React, { useId, useState } from 'react'
import { AssigneeIcon } from './icons'
import { api } from '../../api'

/**
 * Recherche en direct dans l'annuaire AD ; `onPick` reçoit { type, id, displayName }.
 * Motif ARIA « combobox » (#941) : flèches, Entrée, Échap ; l'option active est annoncée.
 */
export default function DirectoryPicker({ onPick, placeholder = 'Tapez au moins 2 caractères…', disabled, id, label = 'Rechercher dans l’annuaire' }) {
  const [q, setQ] = useState('')
  const [results, setResults] = useState([])
  const [active, setActive] = useState(-1)
  // null : rien à dire ; 'none' : l'annuaire a répondu sans résultat ; 'error' : il n'a pas répondu.
  const [status, setStatus] = useState(null)
  const listId = useId()
  const open = results.length > 0

  const search = async (text) => {
    setQ(text)
    setActive(-1)
    if (text.length < 2) { setResults([]); setStatus(null); return }
    try {
      const found = await api.directory.search(text)
      setResults(found)
      setStatus(found.length ? null : 'none')
    } catch {
      setResults([])
      setStatus('error')
    }
  }

  const close = () => { setResults([]); setActive(-1) }
  const pick = (entry) => { onPick(entry); setQ(''); setStatus(null); close() }

  const onKeyDown = (e) => {
    if (!open) return
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault()
      const step = e.key === 'ArrowDown' ? 1 : -1
      // Rien d'actif : Flèche bas part de la première option, Flèche haut de la dernière.
      setActive(a => a < 0 ? (step > 0 ? 0 : results.length - 1) : (a + step + results.length) % results.length)
    } else if (e.key === 'Enter' && active >= 0) {
      // Dans un formulaire, Entrée choisit la personne au lieu d'envoyer le formulaire.
      e.preventDefault()
      pick(results[active])
    } else if (e.key === 'Escape') {
      // Ferme la liste seulement : la boîte qui contient le champ reste ouverte.
      e.preventDefault()
      e.stopPropagation()
      close()
    }
  }

  const optionId = (i) => `${listId}-${i}`

  return (
    <div className="raci-pick">
      {/* Sans `id`, aucun `<label>` ne nomme le champ : `label` le fait. */}
      <input id={id} aria-label={id ? undefined : label} value={q} onChange={e => search(e.target.value)} onKeyDown={onKeyDown}
        placeholder={placeholder} disabled={disabled} role="combobox" aria-autocomplete="list" aria-expanded={open}
        aria-controls={listId} aria-activedescendant={open && active >= 0 ? optionId(active) : undefined} />
      {open && (
        <div className="raci-results" role="listbox" id={listId} aria-label={label}>
          {results.map((r, i) => (
            // mousedown sans effet : le champ garde le foyer jusqu'au choix.
            <div key={r.type + r.id} id={optionId(i)} role="option" aria-selected={i === active}
              className={i === active ? 'active' : undefined} onMouseDown={e => e.preventDefault()} onClick={() => pick(r)}>
              <AssigneeIcon type={r.type} /> {r.displayName} <span className="secondary">({r.id})</span>
            </div>
          ))}
        </div>
      )}
      {status === 'none' && <div className="raci-status secondary small" role="status">Aucun résultat dans l’annuaire.</div>}
      {status === 'error' && <div className="raci-status error small" role="alert">Annuaire injoignable : la recherche n’a pas abouti, réessayer plus tard.</div>}
    </div>
  )
}
