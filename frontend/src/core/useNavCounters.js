import { useEffect, useState } from 'react'
import { api } from '../api'

// NAV-04: counters of the work queues (staging area, Assisted CMDB
// proposals), read again when changing page, at most once a minute. An error
// (older API, network) simply shows no counter.
const MIN_INTERVAL_MS = 60_000
let cache = { values: {}, at: 0 }

/** `enabled`: the user manages at least one perimeter; `key`: the open page. */
export default function useNavCounters(enabled, key) {
  const [values, setValues] = useState(cache.values)
  useEffect(() => {
    if (!enabled) return undefined
    if (Date.now() - cache.at < MIN_INTERVAL_MS) { setValues(cache.values); return undefined }
    let live = true
    cache = { ...cache, at: Date.now() }
    Promise.resolve()
      .then(() => api.console.counters())
      .then((v) => { cache = { values: v ?? {}, at: Date.now() }; if (live) setValues(cache.values) })
      .catch(() => {})
    return () => { live = false }
  }, [enabled, key])
  return enabled ? values : {}
}

/** For the tests: forgets the last read. */
export const resetNavCounters = () => { cache = { values: {}, at: 0 } }
