import React from 'react'
import { numberFr } from '../fields'

/**
 * Shared list pagination: "1–25 of 122", Previous, Next. Nothing when everything fits on one page.
 * `page` starts at 1; `onPage(n)` receives the requested page; `label` names the navigation for screen readers.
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
