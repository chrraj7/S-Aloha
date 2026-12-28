import { useEffect, useState } from 'react'

// Épinglés et récents de l'espace Pilotage (NAV-06), gardés dans ce navigateur
// (localStorage) : un confort, pas une donnée. Ils ne suivent pas l'utilisateur
// d'un poste à l'autre, et tout échec du stockage (navigation privée) les laisse
// en mémoire pour la session.
const KEYS = { pinned: 'tafarina-nav-pinned', recent: 'tafarina-nav-recent' }
const LIMITS = { pinned: 8, recent: 5 }

// Seules des adresses internes : une valeur du stockage n'est jamais une URL externe.
const valid = (e) => e && typeof e.href === 'string' && e.href.startsWith('/') && !e.href.startsWith('//')
  && typeof e.label === 'string' && (e.reference == null || typeof e.reference === 'string')
const clean = (e) => ({ href: e.href, label: e.label.slice(0, 200), ...(e.reference ? { reference: e.reference.slice(0, 40) } : {}) })

function read(key) {
  try {
    const list = JSON.parse(localStorage.getItem(key) || '[]')
    return Array.isArray(list) ? list.filter(valid).map(clean) : []
  } catch {
    return []
  }
}

let state = null
const listeners = new Set()
const current = () => (state ??= { pinned: read(KEYS.pinned), recent: read(KEYS.recent) })

function update(kind, list) {
  state = { ...current(), [kind]: list.slice(0, LIMITS[kind]) }
  try { localStorage.setItem(KEYS[kind], JSON.stringify(state[kind])) } catch { /* stockage indisponible : la liste reste en mémoire */ }
  listeners.forEach((l) => l(state))
}

/** Une fiche vient d'être ouverte : elle passe en tête des récents (`label` = son titre). */
export function noteVisit({ href, reference, title }) {
  const entry = { href, label: title ?? reference ?? href, reference }
  if (!valid(entry)) return
  update('recent', [clean(entry), ...current().recent.filter((e) => e.href !== href)])
}

export const isPinned = (href) => current().pinned.some((e) => e.href === href)

/** Épingle la page (`{ href, label, reference? }`), ou la retire si elle l'était. */
export function togglePin(entry) {
  if (!valid(entry)) return
  const list = current().pinned
  update('pinned', isPinned(entry.href) ? list.filter((e) => e.href !== entry.href) : [...list, clean(entry)])
}

/** Épinglés et récents, à jour au rendu. */
export function useNavMemory() {
  const [s, setS] = useState(current)
  useEffect(() => {
    listeners.add(setS)
    setS(current())
    return () => { listeners.delete(setS) }
  }, [])
  return s
}

/** Pour les tests : relit le stockage. */
export const resetNavMemory = () => { state = null }
