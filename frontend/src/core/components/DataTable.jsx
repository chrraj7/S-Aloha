import React from 'react'

const EMPTY = v => v === null || v === undefined || v === '' || v === false
// Cells placed by a phone card: they do not repeat the name of their column.
const PLACED = ['ref', 'title', 'status', 'actions']

/**
 * Common table (design audit of 2026-12-11, finding A22): a single template for the lists of the application, instead
 * of hand-written tables.
 *
 * - `columns`: `[{ h, v, cell?, label?, hidden?, rowHeader?, className?, style? }]` — `h` the header,
 *   `v(row, index)` the value (an empty value is written "—"), `hidden` a header reserved to screen readers
 *   (actions column), `ariaSort` the announced sort state (`ascending`, `descending`, `none`), `head` header content
 *   other than text ("select all" checkbox; `h` stays the name of the column), `rowHeader` the cell that names the row
 *   (`<th scope="row">`), `cell` the place of the cell in a phone card (`ref`, `title`, `status`, `wide`, `actions`;
 *   the first column is the title if none is), `label` the name written in the card when it differs from the header;
 *   `fold` a secondary column: when the table's frame is narrow, it leaves the columns and is read under the row's
 *   title, as a grey line (nothing is hidden);
 * - `rows`, `rowKey(row, index)` (by default `row.id`), `rowClass(row)`, `rowStyle(row)`;
 * - `caption`: caption read by screen readers (`label`: the name of the table, without a caption); `empty`: sentence
 *   of an empty list (without it, nothing);
 * - `headless`: column headers reserved to screen readers (two-column list that reads on its own);
 * - `compact`: tight rows; `cards` (true by default): one card per row below 640 px;
 * - `wrap` (true by default): frame that scrolls horizontally between 640 px and the table's width; a string gives the
 *   class of the frame instead of `table-wrap`;
 * - `busy`: loading in progress — `aria-busy` and three placeholder rows instead of the rows (`skeleton`: their number).
 */
export default function DataTable({ columns, rows, rowKey = r => r.id, rowClass, rowStyle, caption, label, empty, compact = false, cards = true,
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
          <tr key={rowKey(r, n)} className={rowClass?.(r) || undefined} style={rowStyle?.(r)}>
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
                      return <span key={f.key ?? f.h ?? k}>{k > 0 && ' · '}{f.h}: {EMPTY(v) ? '—' : v}</span>
                    })}</span>)}
                </Cell>)
            })}
          </tr>))}
        {!busy && rows.length === 0 && empty && <tr><td colSpan={cols.length} className="muted">{empty}</td></tr>}
      </tbody>
    </table>)
  return wrap ? <div className={wrap === true ? 'table-wrap' : wrap} style={style}>{table}</div> : table
}
