import { useEffect, useState } from 'react'
import { api } from '../api'

// NAV-04 : compteurs des files de travail (sas de staging, propositions de la CMDB
// assistée), relus en changeant de page, au plus une fois par minute. Une erreur
// (API ancienne, réseau) n'affiche simplement aucun compteur.
const MIN_INTERVAL_MS = 60_000
let cache = { values: {}, at: 0 }

/** `enabled` : l'utilisateur gère au moins un périmètre ; `key` : la page ouverte. */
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

/** Pour les tests : oublie la dernière lecture. */
export const resetNavCounters = () => { cache = { values: {}, at: 0 } }
