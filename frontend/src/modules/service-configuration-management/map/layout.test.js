import { describe, expect, it } from 'vitest'
import { layout, propagation, tableRows, touchedBy, handlesFor, PER_ROW, tierLabel } from './layout'

const node = (key, tier, extra = {}) => ({ key, tier, kind: key.startsWith('service') ? 'service' : 'ci', id: 1, reference: key.toUpperCase(), title: key, distance: 0, ...extra })

describe('cartographie — mise en page en trois tiers (CAR-01)', () => {
  it('range le Tier 2 en haut, le Tier 1 au milieu, le Tier 0 en bas', () => {
    const nodes = [node('db', 0), node('service:1', 2), node('app', 1)]
    const { positions, bands } = layout(nodes, [])
    expect(positions['service:1'].y).toBeLessThan(positions.app.y)
    expect(positions.app.y).toBeLessThan(positions.db.y)
    expect(bands.map(b => b.label)).toEqual([tierLabel(2), tierLabel(1), tierLabel(0)])
  })

  it('place un nœud sous ses voisins (barycentre) et étale un tier trop large sur plusieurs lignes', () => {
    const nodes = [node('a', 1), node('b', 1), node('x', 0), node('y', 0)]
    // x sert b, y sert a : après les passes, x est sous b et y sous a.
    const { positions } = layout(nodes, [{ source: 'b', target: 'x', relation: 'Depends on' }, { source: 'a', target: 'y', relation: 'Depends on' }])
    expect(Math.sign(positions.x.x - positions.y.x)).toBe(Math.sign(positions.b.x - positions.a.x))
    const many = Array.from({ length: PER_ROW + 1 }, (_, i) => node('n' + i, 0))
    const wide = layout(many, []).positions
    expect(new Set(Object.values(wide).map(p => p.y)).size).toBe(2)
  })
})

describe('cartographie — niveaux dans un tier', () => {
  it('place les données sous l’application qui les lit, l’hôte sous la machine qu’il héberge', () => {
    const nodes = [node('app', 1), node('data', 1), node('vm', 0), node('host', 0)]
    const { positions } = layout(nodes, [
      { source: 'app', target: 'data', relation: 'Reads' }, { source: 'host', target: 'vm', relation: 'Hosts' },
    ])
    expect(positions.data.y).toBeGreaterThan(positions.app.y)
    expect(positions.host.y).toBeGreaterThan(positions.vm.y)
  })

  it('ne boucle pas sur un cycle', () => {
    const nodes = [node('a', 0), node('b', 0)]
    const { positions } = layout(nodes, [{ source: 'a', target: 'b', relation: 'Depends on' }, { source: 'b', target: 'a', relation: 'Depends on' }])
    expect(Object.keys(positions)).toHaveLength(2)
  })
})

describe('cartographie — sens de la propagation (CFG-05, CAR-03, CAR-10)', () => {
  it('va de ce qui tombe vers ce qui est touché', () => {
    expect(propagation({ source: 'app', target: 'db', relation: 'Depends on' })).toEqual({ from: 'db', to: 'app' })
    expect(propagation({ source: 'app', target: 'data', relation: 'Reads' })).toEqual({ from: 'data', to: 'app' })
    expect(propagation({ source: 'vm', target: 'app', relation: 'Hosts' })).toEqual({ from: 'vm', to: 'app' })
    expect(propagation({ source: 'app', target: 'service:1', relation: 'Supports' })).toEqual({ from: 'app', to: 'service:1' })
  })
})

describe('cartographie — vue en tableau (CAR-11)', () => {
  it('donne une ligne par relation, puis les nœuds sans relation, du Tier 2 au Tier 0', () => {
    const map = {
      nodes: [node('service:1', 2), node('app', 1, { distance: 1 }), node('seul', 0, { distance: 2 })],
      edges: [{ source: 'app', target: 'service:1', relation: 'Supports' }],
    }
    const rows = tableRows(map)
    expect(rows.map(r => [r.node.key, r.relation, r.other?.key ?? null])).toEqual([['app', 'Supports', 'service:1'], ['seul', '', null]])
  })
})

describe('cartographie — simulation d’une panne (CAR-12)', () => {
  it('suit la propagation de proche en proche, jusqu’au service', () => {
    const map = {
      nodes: [node('service:1', 2), node('app', 1), node('data', 1), node('vm', 0), node('autre', 0)],
      edges: [
        { source: 'app', target: 'service:1', relation: 'Supports' }, { source: 'app', target: 'data', relation: 'Reads' },
        { source: 'vm', target: 'app', relation: 'Hosts' }, { source: 'autre', target: 'vm', relation: 'Depends on' },
      ],
    }
    const { nodes, edges } = touchedBy(map, 'vm')
    expect([...nodes].sort()).toEqual(['app', 'autre', 'service:1'])   // « autre » dépend de la VM
    expect([...edges].sort()).toEqual([0, 2, 3])
    expect(touchedBy(map, 'service:1').nodes.size).toBe(0)
  })
})

describe('cartographie — points d’attache des arêtes (CAR-10)', () => {
  it('relie deux lignes voisines par le haut et le bas, et fait passer par le côté une arête qui saute une ligne', () => {
    const nodes = [node('service:1', 2), node('app', 1), node('vm', 0), node('host', 0)]
    const edges = [{ source: 'app', target: 'service:1', relation: 'Supports' }, { source: 'vm', target: 'app', relation: 'Hosts' },
      { source: 'host', target: 'vm', relation: 'Hosts' }, { source: 'host', target: 'service:1', relation: 'Supports' }]
    const { positions } = layout(nodes, edges)
    expect(handlesFor(positions.app, positions['service:1'])).toEqual({ source: 's-top', target: 't-bottom' })
    expect(handlesFor(positions['service:1'], positions.app)).toEqual({ source: 's-bottom', target: 't-top' })
    expect(handlesFor(positions.host, positions['service:1'])).toEqual({ source: 's-right', target: 't-right' })
    expect(handlesFor({ x: 0, y: 10 }, { x: 300, y: 10 })).toEqual({ source: 's-bottom', target: 't-bottom' })
  })
})
