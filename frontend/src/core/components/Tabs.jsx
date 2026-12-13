import React, { useId, useRef } from 'react'

/**
 * Identifiers of a tab bar and its panels (finding 90 of the 2026-11-30 audit):
 * `panel(id)` gives the panel its role, its identifier and the tab that names it.
 */
export function useTabs() {
  const base = useId()
  const tabId = id => `${base}-tab-${id}`
  const panelId = id => `${base}-panel-${id}`
  return {
    tabId, panelId,
    panel: id => ({ role: 'tabpanel', id: panelId(id), 'aria-labelledby': tabId(id), tabIndex: 0 }),
  }
}

/**
 * Tab bar following the ARIA "Tabs" pattern: `tablist`, `tab` tied to its panel
 * (`aria-controls`), a single tab in the tab order, left and right arrows (wrapping
 * around), Home and End; the tab reached with the keyboard is chosen at once.
 *
 * A bar wider than its space wraps onto the next line (`.tabs`): no tab is hidden.
 *
 * `tabs`: `[{ id, label, content? }]`, `content` replacing the label (badge, tile);
 * `tabClass(tab, on)`: class of a tab (by default `on` for the chosen tab).
 */
export default function Tabs({ ids, tabs, current, onSelect, label, className = 'tabs', tabClass = (t, on) => (on ? 'on' : '') }) {
  const refs = useRef({})
  const keys = (e, i) => {
    const last = tabs.length - 1
    const next = { ArrowRight: i === last ? 0 : i + 1, ArrowLeft: i === 0 ? last : i - 1, Home: 0, End: last }[e.key]
    if (next === undefined) return
    e.preventDefault()
    const t = tabs[next]
    onSelect(t.id)
    refs.current[t.id]?.focus()
  }
  return (
    <div className={className} role="tablist" aria-label={label}>
      {tabs.map((t, i) => {
        const on = t.id === current
        return (
          <button key={t.id} ref={el => { refs.current[t.id] = el }} type="button" role="tab" id={ids.tabId(t.id)}
            aria-selected={on} aria-controls={on ? ids.panelId(t.id) : undefined} tabIndex={on ? 0 : -1}
            className={tabClass(t, on) || undefined} onClick={() => onSelect(t.id)} onKeyDown={e => keys(e, i)}>
            {t.content ?? t.label}
          </button>)
      })}
    </div>
  )
}
