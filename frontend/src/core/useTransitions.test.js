import { describe, expect, it } from 'vitest'
import { reachable } from './useTransitions'

const graph = { New: ['In progress', 'Resolved'], Closed: [] }

describe('reachable — statuts proposés (SOC-05)', () => {
  it('propose le statut courant et ses successeurs seulement', () => {
    expect(['New', 'In progress', 'On hold', 'Resolved', 'Closed'].filter(s => reachable(graph, 'New', s)))
      .toEqual(['New', 'In progress', 'Resolved'])
  })
  it('un statut final ne propose que lui-même', () => {
    expect(['New', 'Closed'].filter(s => reachable(graph, 'Closed', s))).toEqual(['Closed'])
  })
  it('sans graphe (pas encore chargé), tout reste proposé', () => {
    expect(reachable(null, 'New', 'Closed')).toBe(true)
  })
})
