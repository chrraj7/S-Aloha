import { useEffect, useState } from 'react'
import { api } from '../api'

// Optional features enabled by the Admin (OPT-04): the interface shows only
// what exists. Read at sign-in and when the console opens, then kept
// 30 seconds; an error (older API, network) counts as "none": nothing optional is shown.
const MAX_AGE_MS = 30_000
let cache = { keys: new Set(), at: 0 }
let pending = null
const listeners = new Set()

const publish = keys => {
  cache = { keys, at: Date.now() }
  listeners.forEach(l => l(keys))
  return keys
}

/** Reads the list again; `force` ignores the cache (sign-in, console opening, activation). */
export function refreshFeatures(force = false) {
  if (!force && Date.now() - cache.at < MAX_AGE_MS) return Promise.resolve(cache.keys)
  if (!pending) {
    pending = Promise.resolve()
      .then(() => api.features())
      .then(list => new Set(Array.isArray(list) ? list : []))
      .catch(() => new Set())
      .then(publish)
      .finally(() => { pending = null })
  }
  return pending
}

/** Set of enabled keys, up to date at render; empty until the first read has come back. */
export function useFeatures() {
  const [keys, setKeys] = useState(cache.keys)
  useEffect(() => {
    listeners.add(setKeys)
    refreshFeatures()
    return () => { listeners.delete(setKeys) }
  }, [])
  return keys
}

/** Has the first read come back? Before that, the empty set does not yet mean "nothing enabled". */
export const featuresKnown = () => cache.at > 0

/** For the tests: starts again from an empty cache. */
export const resetFeatures = () => { cache = { keys: new Set(), at: 0 }; pending = null }
