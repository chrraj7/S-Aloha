import { useEffect, useState } from 'react'

// Pinned and recent items of the Steering space (NAV-06), kept in this browser
// (localStorage): a convenience, not data. They do not follow the user
// from one workstation to another, and any storage failure (private browsing) keeps them
// in memory for the session.
const KEYS = { pinned: 's-aloha-nav-pinned', recent: 's-aloha-nav-recent' }
const LIMITS = { pinned: 8, recent: 5 }

// Internal addresses only: a stored value is never an external URL.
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
  try { localStorage.setItem(KEYS[kind], JSON.stringify(state[kind])) } catch { /* storage unavailable: the list stays in memory */ }
  listeners.forEach((l) => l(state))
}

/** A record has just been opened: it moves to the top of the recent items (`label` = its title). */
export function noteVisit({ href, reference, title }) {
  const entry = { href, label: title ?? reference ?? href, reference }
  if (!valid(entry)) return
  update('recent', [clean(entry), ...current().recent.filter((e) => e.href !== href)])
}

export const isPinned = (href) => current().pinned.some((e) => e.href === href)

/** Pins the page (`{ href, label, reference? }`), or unpins it if it was pinned. */
export function togglePin(entry) {
  if (!valid(entry)) return
  const list = current().pinned
  update('pinned', isPinned(entry.href) ? list.filter((e) => e.href !== entry.href) : [...list, clean(entry)])
}

/** Pinned and recent items, up to date at render. */
export function useNavMemory() {
  const [s, setS] = useState(current)
  useEffect(() => {
    listeners.add(setS)
    setS(current())
    return () => { listeners.delete(setS) }
  }, [])
  return s
}

/** For the tests: reads the storage again. */
export const resetNavMemory = () => { state = null }
