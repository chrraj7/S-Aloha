import { useEffect, useState } from 'react'
import { api } from '../api'

// A single request per page session: the list serves all the forms.
let cache = null

/** My perimeters in service, with my role on each (PER-03, PER-04). */
export default function usePerimeters() {
  const [list, setList] = useState(cache ?? [])
  useEffect(() => {
    // Without a list (API unavailable, tests), no picker: the API picks the perimeter automatically.
    if (cache || !api.perimeters?.mine) return
    api.perimeters.mine().then(l => { cache = l; setList(l) }).catch(() => setList([]))
  }, [])
  return list
}

/** Name of a perimeter, or failing that its number. */
export const perimeterName = (list, id) => list.find(p => p.id === id)?.name ?? (id ? `Perimeter no. ${id}` : '')
