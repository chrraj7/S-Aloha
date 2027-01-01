import { useEffect, useState } from 'react'
import { api } from '../api'
import { onSessionEnd } from './sessionEnd'

// Une seule requête par session de page : la liste sert à tous les formulaires. La demande en cours est gardée aussi :
// plusieurs formulaires montés ensemble attendent la même réponse au lieu de refaire chacun la demande (#962).
let cache = null
let pending = null
// La déconnexion oublie la liste et la demande en cours ; `gen` change, et une réponse demandée avant n'est ni gardée
// ni affichée : le compte suivant lit la sienne.
let gen = 0
onSessionEnd(() => { cache = null; pending = null; gen += 1 })

/** Mes périmètres en service, avec mon rôle sur chacun (PER-03, PER-04). */
export default function usePerimeters() {
  const [list, setList] = useState(cache ?? [])
  useEffect(() => {
    // Sans liste (API indisponible, tests), aucun sélecteur : l'API retient le périmètre d'office.
    if (cache || !api.perimeters?.mine) return
    let live = true
    const mineGen = gen
    // Un échec n'est pas gardé : une page suivante redemande.
    if (!pending) {
      const asked = api.perimeters.mine().then(l => { if (mineGen === gen) cache = l; return l })
        .finally(() => { if (pending === asked) pending = null })
      pending = asked
    }
    pending.then(l => { if (live && mineGen === gen) setList(l) }, () => { if (live && mineGen === gen) setList([]) })
    return () => { live = false }
  }, [])
  return list
}

/** Nom d'un périmètre, ou à défaut son numéro. */
export const perimeterName = (list, id) => list.find(p => p.id === id)?.name ?? (id ? `Périmètre n° ${id}` : '')
