import React from 'react'

/** Largeurs des lignes du squelette : un texte, pas un bloc uniforme. */
const WIDTHS = [92, 76, 84, 60, 70]

/**
 * Chargement commun (constat 89 de l'audit du 2026-11-30) : un squelette aux dimensions du
 * contenu attendu au lieu de « Chargement… » en texte brut, annoncé aux lecteurs d'écran
 * (`role="status"`, `aria-busy`). `page` : titre et lignes, pour une page ou une fiche entière ;
 * `lines` : nombre de lignes.
 */
export default function Loading({ lines = 3, page = false, label = 'Chargement…' }) {
  return (
    <div className={page ? 'loading loading-page' : 'loading'} role="status" aria-busy="true">
      <span className="sr-only">{label}</span>
      {page && <span className="skeleton skeleton-title" aria-hidden="true" />}
      {Array.from({ length: lines }, (_, i) => (
        <span key={i} className="skeleton" aria-hidden="true" style={{ width: WIDTHS[i % WIDTHS.length] + '%' }} />))}
    </div>
  )
}
