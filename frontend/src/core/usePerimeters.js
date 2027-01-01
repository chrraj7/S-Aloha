import { useEffect, useState } from 'react'
import { api } from '../api'

// Une seule requête par session de page : la liste sert à tous les formulaires. La demande en cours est gardée aussi :
// plusieurs formulaires montés ensemble attendent la même réponse au lieu de refaire chacun la demande (#962).
let cache = null
let pending = null

/** Mes périmètres en service, avec mon rôle sur chacun (PER-03, PER-04). */
export default function usePerimeters() {
  const [list, setList] = useState(cache ?? [])
  useEffect(() => {
    // Sans liste (API indisponible, tests), aucun sélecteur : l'API retient le périmètre d'office.
    if (cache || !api.perimeters?.mine) return
    let live = true
    // Un échec n'est pas gardé : une page suivante redemande.
    pending ??= api.perimeters.mine().then(l => { cache = l; return l }).finally(() => { pending = null })
    pending.then(l => { if (live) setList(l) }, () => { if (live) setList([]) })
    return () => { live = false }
  }, [])
  return list
}

/** Nom d'un périmètre, ou à défaut son numéro. */
export const perimeterName = (list, id) => list.find(p => p.id === id)?.name ?? (id ? `Périmètre n° ${id}` : '')
