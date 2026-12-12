import React from 'react'

const EMPTY = v => v === null || v === undefined || v === '' || v === false
// Cellules placées par la carte d'un téléphone : elles ne répètent pas le nom de leur colonne.
const PLACED = ['ref', 'title', 'status', 'actions']

/**
 * Tableau commun (audit de design du 2026-12-11, constat A22) : un seul gabarit pour les listes de
 * l'application, à la place des tableaux écrits à la main.
 *
 * - `columns` : `[{ h, v, cell?, label?, hidden?, className?, style? }]` — `h` l'en-tête, `v(row, index)` la
 *   valeur (une valeur vide s'écrit « — »), `hidden` un en-tête réservé aux lecteurs d'écran (colonne
 *   d'actions), `cell` la place de la cellule dans la carte d'un téléphone (`ref`, `title`, `status`,
 *   `wide`, `actions` ; la première colonne est le titre si aucune ne l'est), `label` le nom écrit dans la
 *   carte quand il diffère de l'en-tête ;
 * - `rows`, `rowKey(row, index)` (par défaut `row.id`), `rowClass(row)`, `rowStyle(row)` ;
 * - `caption` : légende lue par les lecteurs d'écran (`label` : le nom du tableau, sans légende) ; `empty` : phrase d'une liste vide (sans elle, rien) ;
 * - `compact` : lignes serrées ; `cards` (vrai par défaut) : une carte par ligne sous 640 px ;
 * - `wrap` (vrai par défaut) : cadre qui défile en largeur entre 640 px et la largeur du tableau.
 */
export default function DataTable({ columns, rows, rowKey = r => r.id, rowClass, rowStyle, caption, label, empty, compact = false, cards = true,
  wrap = true, className = '', style }) {
  const cols = columns.filter(Boolean)
  const titled = cols.some(c => c.cell === 'title' || c.cell === 'ref')
  const place = (c, i) => c.cell ?? (!titled && i === 0 ? 'title' : undefined)
  const table = (
    <table className={[compact && 'compact', cards && 'cards', className].filter(Boolean).join(' ') || undefined} style={wrap ? undefined : style}
      aria-label={label}>
      {caption && <caption className="sr-only">{caption}</caption>}
      <thead><tr>{cols.map((c, i) => (
        <th key={c.key ?? c.h ?? i} scope="col" className={c.className} style={c.style}>{c.hidden ? <span className="sr-only">{c.h}</span> : c.h}</th>))}</tr></thead>
      <tbody>
        {rows.map((r, n) => (
          <tr key={rowKey(r, n)} className={rowClass?.(r) || undefined} style={rowStyle?.(r)}>
            {cols.map((c, i) => {
              const cell = place(c, i), value = c.v(r, n)
              return (
                <td key={c.key ?? c.h ?? i} data-cell={cell} data-label={PLACED.includes(cell) ? c.label : c.label ?? c.h}
                  className={c.className} style={c.style}>{EMPTY(value) ? '—' : value}</td>)
            })}
          </tr>))}
        {rows.length === 0 && empty && <tr><td colSpan={cols.length} className="muted">{empty}</td></tr>}
      </tbody>
    </table>)
  return wrap ? <div className="table-wrap" style={style}>{table}</div> : table
}
