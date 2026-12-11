import React, { useEffect, useId, useRef, useState } from 'react'

/**
 * Identifiants d'une barre d'onglets et de ses panneaux (constat 90 de l'audit du 2026-11-30) :
 * `panel(id)` donne au panneau son rôle, son identifiant et l'onglet qui le nomme.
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
 * Barre d'onglets selon le motif ARIA « Tabs » : `tablist`, `tab` relié à son panneau
 * (`aria-controls`), un seul onglet dans l'ordre de tabulation, flèches gauche et droite (en
 * boucle), Début et Fin ; l'onglet atteint au clavier est aussitôt choisi.
 *
 * Une barre plus large que sa place défile : `more-start` et `more-end` disent de quel côté il
 * reste des onglets (bord estompé), et l'onglet choisi est ramené en entier dans la barre.
 *
 * `tabs` : `[{ id, label, content? }]`, `content` remplaçant le libellé (pastille, tuile) ;
 * `tabClass(tab, on)` : classe d'un onglet (par défaut `on` pour l'onglet choisi).
 */
export default function Tabs({ ids, tabs, current, onSelect, label, className = 'tabs', tabClass = (t, on) => (on ? 'on' : '') }) {
  const refs = useRef({})
  const list = useRef(null)
  const [more, setMore] = useState({ start: false, end: false })
  useEffect(() => {
    const el = list.current
    if (!el) return undefined
    const measure = () => {
      const start = el.scrollLeft > 1
      const end = el.scrollLeft + el.clientWidth < el.scrollWidth - 1
      setMore(m => (m.start === start && m.end === end ? m : { start, end }))
    }
    measure()
    el.addEventListener('scroll', measure, { passive: true })
    const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(measure)
    observer?.observe(el)
    return () => { el.removeEventListener('scroll', measure); observer?.disconnect() }
  }, [tabs.length])
  // Défilement horizontal seulement : `scrollIntoView` ferait aussi défiler la page.
  useEffect(() => {
    const el = list.current, tab = refs.current[current]
    if (!el || !tab) return
    const box = el.getBoundingClientRect(), t = tab.getBoundingClientRect()
    if (t.left < box.left) el.scrollLeft -= box.left - t.left + 32
    else if (t.right > box.right) el.scrollLeft += t.right - box.right + 32
  }, [current])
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
    <div ref={list} className={`${className}${more.start ? ' more-start' : ''}${more.end ? ' more-end' : ''}`} role="tablist" aria-label={label}>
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
