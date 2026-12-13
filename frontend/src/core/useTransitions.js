import { useEffect, useState } from 'react'

/**
 * Graph of the allowed transitions of a practice (SOC-05), served by the API:
 * { status: [reachable statuses] }. Null as long as it is not loaded (or if
 * the API does not expose it): the status list then stays complete, the API
 * remaining the sole judge.
 */
export default function useTransitions(load) {
  const [graph, setGraph] = useState(null)
  useEffect(() => {
    if (!load) return
    let alive = true
    load().then(g => { if (alive) setGraph(g) }).catch(() => {})
    return () => { alive = false }
  }, [load])
  return graph
}

/** The current status and those reachable from it. */
export const reachable = (graph, current, status) =>
  status === current || !graph || (graph[current] ?? []).includes(status)
