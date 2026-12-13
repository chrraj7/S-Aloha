import React from 'react'

/** Widths of the skeleton's lines: a text, not a uniform block. */
const WIDTHS = [92, 76, 84, 60, 70]

/**
 * Common loading state (finding 89 of the audit of 2026-11-30): a skeleton of the dimensions of the expected content
 * instead of plain "Loading…" text, announced to screen readers (`role="status"`, `aria-busy`). `page`: title and
 * lines, for a whole page or record; `lines`: number of lines.
 */
export default function Loading({ lines = 3, page = false, label = 'Loading…' }) {
  return (
    <div className={page ? 'loading loading-page' : 'loading'} role="status" aria-busy="true">
      <span className="sr-only">{label}</span>
      {page && <span className="skeleton skeleton-title" aria-hidden="true" />}
      {Array.from({ length: lines }, (_, i) => (
        <span key={i} className="skeleton" aria-hidden="true" style={{ width: WIDTHS[i % WIDTHS.length] + '%' }} />))}
    </div>
  )
}
