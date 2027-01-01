import React from 'react'

const EMPTY = v => v === null || v === undefined || v === '' || v === false
// Cellules placées par la carte d'un téléphone : elles ne répètent pas le nom de leur colonne.
const PLACED = ['ref', 'title', 'status', 'actions']

/**
 * Tableau commun (audit de design du 2026-12-11, constat A22) : un seul gabarit pour les listes de
 * l'application, à la place des tableaux écrits à la main.
 *
 * - `columns` : `[{ h, v, cell?, label?, hidden?, rowHeader?, className?, style? }]` — `h` l'en-tête,
 *   `v(row, index)` la valeur (une valeur vide s'écrit « — »), `hidden` un en-tête réservé aux lecteurs d'écran
 *   (colonne d'actions), `ariaSort` l'état de tri annoncé (`ascending`, `descending`, `none`), `head` un contenu d'en-tête autre que du texte (case « tout sélectionner » ; `h` reste le
 *   nom de la colonne), `rowHeader` la cellule qui nomme la ligne (`<th scope="row">`), `cell` la place de la cellule dans la carte d'un téléphone (`ref`, `title`, `status`,
 *   `wide`, `actions` ; la première colonne est le titre si aucune ne l'est), `label` le nom écrit dans la
 *   carte quand il diffère de l'en-tête ;
 *   `fold` une colonne secondaire : quand le cadre du tableau est étroit, elle quitte les colonnes et se lit sous
 *   le titre de la ligne, en ligne grise (rien n'est masqué) ;
 * - `rows`, `rowKey(row, index)` (par défaut `row.id`), `rowClass(row)`, `rowStyle(row)` ;
 * - `onRowClick(row)` : un clic sur la ligne, hors de ses liens, boutons et champs, et hors d'une sélection de texte. Un raccourci de
 *   la souris : la même action doit s'offrir au clavier par un bouton de la ligne ;
 * - `caption` : légende lue par les lecteurs d'écran (`label` : le nom du tableau, sans légende) ; `empty` : phrase d'une liste vide (sans elle, rien) ;
 * - `headless` : en-têtes de colonne réservés aux lecteurs d'écran (liste à deux colonnes qui se lit seule) ;
 * - `compact` : lignes serrées ; `cards` (vrai par défaut) : une carte par ligne sous 640 px ;
 * - `wrap` (vrai par défaut) : cadre qui défile en largeur entre 640 px et la largeur du tableau ; une chaîne
 *   donne la classe du cadre à la place de `table-wrap` ;
 * - `busy` : chargement en cours — `aria-busy` et trois lignes d'attente à la place des lignes (`skeleton` : leur nombre).
 */
export default function DataTable({ columns, rows, rowKey = r => r.id, rowClass, rowStyle, onRowClick, caption, label, empty, compact = false, cards = true,
  wrap = true, busy = false, skeleton = 3, headless = false, className = '', style }) {
  const cols = columns.filter(Boolean)
  const titled = cols.some(c => c.cell === 'title' || c.cell === 'ref')
  const place = (c, i) => c.cell ?? (!titled && i === 0 ? 'title' : undefined)
  const folded = cols.filter(c => c.fold)
  const cls = c => [c.className, c.fold && 'col-fold'].filter(Boolean).join(' ') || undefined
  const table = (
    <table className={[compact && 'compact', cards && 'cards', className].filter(Boolean).join(' ') || undefined} style={wrap ? undefined : style}
      aria-label={label} aria-busy={busy || undefined}>
      {caption && <caption className="sr-only">{caption}</caption>}
      <thead className={headless ? 'sr-only' : undefined}><tr>{cols.map((c, i) => (
        <th key={c.key ?? c.h ?? i} scope="col" className={cls(c)} style={c.style} aria-sort={c.ariaSort}>{c.head ?? (c.hidden ? <span className="sr-only">{c.h}</span> : c.h)}</th>))}</tr></thead>
      <tbody>
        {busy && Array.from({ length: skeleton }, (_, n) => (
          <tr key={'attente-' + n} aria-hidden="true" className="skeleton-row">
            {cols.map((c, i) => <td key={c.key ?? c.h ?? i}><span className="skeleton" /></td>)}
          </tr>))}
        {rows.map((r, n) => (
          <tr key={rowKey(r, n)} className={rowClass?.(r) || undefined} style={rowStyle?.(r)}
            onClick={onRowClick && (e => { if (!e.target.closest('a, button, input, select, label') && !window.getSelection()?.toString()) onRowClick(r) })}>
            {cols.map((c, i) => {
              const cell = place(c, i), value = c.v(r, n)
              const Cell = c.rowHeader ? 'th' : 'td'
              return (
                <Cell key={c.key ?? c.h ?? i} scope={c.rowHeader ? 'row' : undefined} data-cell={cell}
                  data-label={PLACED.includes(cell) ? c.label : c.label ?? c.h} className={cls(c)} style={c.style}>
                  {EMPTY(value) ? '—' : value}
                  {cell === 'title' && folded.length > 0 && (
                    <span className="row-folded">{folded.map((f, k) => {
                      const v = f.v(r, n)
                      return <span key={f.key ?? f.h ?? k}>{k > 0 && ' · '}{f.h} : {EMPTY(v) ? '—' : v}</span>
                    })}</span>)}
                </Cell>)
            })}
          </tr>))}
        {!busy && rows.length === 0 && empty && <tr><td colSpan={cols.length} className="muted">{empty}</td></tr>}
      </tbody>
    </table>)
  return wrap ? <div className={wrap === true ? 'table-wrap' : wrap} style={style}>{table}</div> : table
}
