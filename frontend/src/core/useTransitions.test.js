import { describe, expect, it } from 'vitest'
import { reachable } from './useTransitions'

const graph = { New: ['In progress', 'Resolved'], Closed: [] }

describe('reachable — offered statuses (SOC-05)', () => {
  it('offers the current status and its successors only', () => {
    expect(['New', 'In progress', 'On hold', 'Resolved', 'Closed'].filter(s => reachable(graph, 'New', s)))
      .toEqual(['New', 'In progress', 'Resolved'])
  })
  it('a final status offers only itself', () => {
    expect(['New', 'Closed'].filter(s => reachable(graph, 'Closed', s))).toEqual(['Closed'])
  })
  it('without a graph (not loaded yet), everything stays offered', () => {
    expect(reachable(null, 'New', 'Closed')).toBe(true)
  })
})
