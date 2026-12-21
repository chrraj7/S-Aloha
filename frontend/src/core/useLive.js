import { useCallback, useEffect, useRef, useState } from 'react'

/**
 * Lecture « en direct » (SCM-26) : à l'ouverture, puis toutes les `period` millisecondes tant que la page est à l'écran,
 * et au retour sur l'onglet si la dernière lecture est plus ancienne. Un échec garde les dernières données : `error` dit
 * alors qu'elles sont périmées, `readAt` de quand elles datent. `load` doit être stable (useCallback) : s'il change, tout
 * repart de zéro. Aucune dépendance : une simple relecture périodique.
 */
export default function useLive(load, period) {
  const [state, setState] = useState({ data: null, readAt: null, error: '', busy: true })
  const last = useRef(0)
  const run = useRef(0)
  const read = useCallback(() => {
    const mine = ++run.current
    last.current = Date.now()
    setState(s => ({ ...s, busy: true }))
    return load().then(
      data => { if (mine === run.current) setState({ data, readAt: new Date(), error: '', busy: false }) },
      e => { if (mine === run.current) setState(s => ({ ...s, error: e.message, busy: false })) })
  }, [load])
  useEffect(() => {
    setState({ data: null, readAt: null, error: '', busy: true })
    read()
    const timer = setInterval(() => { if (!document.hidden) read() }, period)
    const onVisible = () => { if (!document.hidden && Date.now() - last.current >= period) read() }
    document.addEventListener('visibilitychange', onVisible)
    return () => { run.current++; clearInterval(timer); document.removeEventListener('visibilitychange', onVisible) }
  }, [read, period])
  return { ...state, read }
}
