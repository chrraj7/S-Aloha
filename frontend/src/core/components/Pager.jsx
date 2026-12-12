import React from 'react'
import { numberFr } from '../fields'

/**
 * Pagination commune des listes : « 1–25 sur 122 », Précédent, Suivant. Rien quand tout tient sur une page.
 * `page` commence à 1 ; `onPage(n)` reçoit la page demandée ; `label` nomme la navigation aux lecteurs d'écran.
 */
export default function Pager({ page, size, total, onPage, label = 'List pages' }) {
  if (!(total > size)) return null
  const first = (page - 1) * size + 1
  const last = Math.min(page * size, total)
  return (
    <nav className="pager" aria-label={label}>
      <span>{numberFr(first)}–{numberFr(last)} of {numberFr(total)}</span>
      <span className="pager-buttons">
        <button type="button" className="btn ghost small" disabled={page <= 1} onClick={() => onPage(page - 1)}>‹ Previous</button>
        <button type="button" className="btn ghost small" disabled={last >= total} onClick={() => onPage(page + 1)}>Next ›</button>
      </span>
    </nav>
  )
}
