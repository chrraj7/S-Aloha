import { describe, expect, it } from 'vitest'
import {
  layout, propagation, tableRows, touchedBy, touchedByMany, handlesFor, PER_ROW, tierLabel,
  neighborhood, shortestPath, foldableClusters, filterMap, isFlowRelation, nodeDegrees,
} from './layout'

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
    const { positions } = layout(nodes, [{ source: 'b', target: 'x', relation: 'Dépend de' }, { source: 'a', target: 'y', relation: 'Dépend de' }])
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
      { source: 'app', target: 'data', relation: 'Lit' }, { source: 'host', target: 'vm', relation: 'Héberge' },
    ])
    expect(positions.data.y).toBeGreaterThan(positions.app.y)
    expect(positions.host.y).toBeGreaterThan(positions.vm.y)
  })

  it('ne boucle pas sur un cycle', () => {
    const nodes = [node('a', 0), node('b', 0)]
    const { positions } = layout(nodes, [{ source: 'a', target: 'b', relation: 'Dépend de' }, { source: 'b', target: 'a', relation: 'Dépend de' }])
    expect(Object.keys(positions)).toHaveLength(2)
  })
})

describe('cartographie — sens de la propagation (CFG-05, CAR-03, CAR-10)', () => {
  it('va de ce qui tombe vers ce qui est touché', () => {
    expect(propagation({ source: 'app', target: 'db', relation: 'Dépend de' })).toEqual({ from: 'db', to: 'app' })
    expect(propagation({ source: 'app', target: 'data', relation: 'Lit' })).toEqual({ from: 'data', to: 'app' })
    expect(propagation({ source: 'vm', target: 'app', relation: 'Héberge' })).toEqual({ from: 'vm', to: 'app' })
    expect(propagation({ source: 'app', target: 'service:1', relation: 'Supporte' })).toEqual({ from: 'app', to: 'service:1' })
  })
})

describe('cartographie — vue en tableau (CAR-11)', () => {
  it('donne une ligne par relation, puis les nœuds sans relation, du Tier 2 au Tier 0', () => {
    const map = {
      nodes: [node('service:1', 2), node('app', 1, { distance: 1 }), node('seul', 0, { distance: 2 })],
      edges: [{ source: 'app', target: 'service:1', relation: 'Supporte' }],
    }
    const rows = tableRows(map)
    expect(rows.map(r => [r.node.key, r.relation, r.other?.key ?? null])).toEqual([['app', 'Supporte', 'service:1'], ['seul', '', null]])
  })
})

describe('cartographie — simulation d’une panne (CAR-12)', () => {
  it('suit la propagation de proche en proche, jusqu’au service', () => {
    const map = {
      nodes: [node('service:1', 2), node('app', 1), node('data', 1), node('vm', 0), node('autre', 0)],
      edges: [
        { source: 'app', target: 'service:1', relation: 'Supporte' }, { source: 'app', target: 'data', relation: 'Lit' },
        { source: 'vm', target: 'app', relation: 'Héberge' }, { source: 'autre', target: 'vm', relation: 'Dépend de' },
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
    const edges = [{ source: 'app', target: 'service:1', relation: 'Supporte' }, { source: 'vm', target: 'app', relation: 'Héberge' },
      { source: 'host', target: 'vm', relation: 'Héberge' }, { source: 'host', target: 'service:1', relation: 'Supporte' }]
    const { positions } = layout(nodes, edges)
    expect(handlesFor(positions.app, positions['service:1'])).toEqual({ source: 's-top', target: 't-bottom' })
    expect(handlesFor(positions['service:1'], positions.app)).toEqual({ source: 's-bottom', target: 't-top' })
    expect(handlesFor(positions.host, positions['service:1'])).toEqual({ source: 's-right', target: 't-right' })
    expect(handlesFor({ x: 0, y: 10 }, { x: 300, y: 10 })).toEqual({ source: 's-bottom', target: 't-bottom' })
    expect(handlesFor({ x: 0, y: 0 }, { x: 300, y: 0 }, 'horizontal')).toEqual({ source: 's-right', target: 't-left' })
  })
})

describe('cartographie — orientation horizontale et repli de tiers', () => {
  it('range Tier 0 à gauche, Tier 1 au milieu, Tier 2 à droite en mode horizontal', () => {
    const nodes = [node('db', 0), node('service:1', 2), node('app', 1)]
    const { positions, bands } = layout(nodes, [], { orientation: 'horizontal' })
    expect(positions.db.x).toBeLessThan(positions.app.x)
    expect(positions.app.x).toBeLessThan(positions['service:1'].x)
    expect(bands.map(b => b.tier)).toEqual([0, 1, 2])
  })

  it('replie un tier sans placer ses nœuds tout en gardant son compteur', () => {
    const nodes = [node('service:1', 2), node('app', 1), node('vm', 0)]
    const { positions, bands } = layout(nodes, [], { collapsedTiers: new Set([0]) })
    expect(positions.vm).toBeUndefined()
    expect(bands.find(b => b.tier === 0).collapsed).toBe(true)
    expect(bands.find(b => b.tier === 0).count).toBe(1)
  })
})

describe('cartographie — multi-pannes, projecteur, chemin A→B et clusters', () => {
  const sample = {
    nodes: [
      node('service:1', 2, { criticality: 'Critique' }),
      node('service:2', 2, { criticality: 'Élevée' }),
      node('app1', 1),
      node('app2', 1),
      node('db', 1),
      node('host', 0),
      node('vm1', 0), node('vm2', 0), node('vm3', 0), node('vm4', 0),
      node('alone', 0),
    ],
    edges: [
      { source: 'app1', target: 'service:1', relation: 'Supporte' },
      { source: 'app2', target: 'service:2', relation: 'Supporte' },
      { source: 'app1', target: 'db', relation: 'Écrit' },
      { source: 'app2', target: 'db', relation: 'Lit' },
      { source: 'host', target: 'vm1', relation: 'Héberge' },
      { source: 'host', target: 'vm2', relation: 'Héberge' },
      { source: 'host', target: 'vm3', relation: 'Héberge' },
      { source: 'host', target: 'vm4', relation: 'Héberge' },
    ],
  }

  it('calcule les distances d’impact en simulation multi-pannes', () => {
    const res = touchedByMany(sample, ['db', 'host'])
    expect(res.distances.get('db')).toBe(0)
    expect(res.distances.get('app1')).toBe(1)
    expect(res.distances.get('service:1')).toBe(2)
    expect(res.distances.get('vm1')).toBe(1)
    expect(res.nodes.has('db')).toBe(false)
    expect(res.nodes.has('service:2')).toBe(true)
  })

  it('isole le voisinage amont, aval ou complet (mode projecteur)', () => {
    expect([...neighborhood(sample, 'app1', 'upstream').nodes].sort()).toEqual(['app1', 'db'])
    expect([...neighborhood(sample, 'app1', 'downstream').nodes].sort()).toEqual(['app1', 'service:1'])
    expect([...neighborhood(sample, 'app1', 'both').nodes].sort()).toEqual(['app1', 'db', 'service:1'])
  })

  it('trouve le plus court chemin entre deux éléments ou signale son absence', () => {
    const p = shortestPath(sample, 'service:1', 'service:2')
    expect(p.found).toBe(true)
    expect([...p.nodes].sort()).toEqual(['app1', 'app2', 'db', 'service:1', 'service:2'])
    expect(p.edges.size).toBe(4)
    expect(shortestPath(sample, 'service:1', 'alone').found).toBe(false)
  })

  it('garde à chaque arête dessinée son rang dans la carte entière, par lequel les analyses la désignent', () => {
    const { map } = filterMap(sample, { relationKind: 'flow' })
    expect(map.edges.map(e => e.index)).toEqual([2, 3])
    expect(map.edges.every(e => sample.edges[e.index].source === e.source)).toBe(true)
  })

  it('donne à une bande étroite la place de son titre', () => {
    const { bands, width } = layout([node('seul', 0)], [])
    expect(bands.every(b => b.width >= 460)).toBe(true)
    expect(bands[0].x + bands[0].width / 2).toBe(width / 2)
  })

  it('calcule les degrés amont/aval', () => {
    const deg = nodeDegrees(sample)
    expect(deg.get('db')).toEqual({ up: 0, down: 2 })
    expect(deg.get('app1')).toEqual({ up: 1, down: 1 })
  })

  it('identifie les clusters d’hébergement repliables et filtre relations/isolés', () => {
    expect(isFlowRelation('Écrit')).toBe(true)
    expect(isFlowRelation('Héberge')).toBe(false)
    const clusters = foldableClusters(sample)
    expect(clusters.get('host')?.size).toBe(4)

    const filtered = filterMap(sample, { relationKind: 'structure', hideIsolated: true, collapsedClusters: new Set(['host']) })
    expect(filtered.clusterSizes.get('host')).toBe(4)
    expect(filtered.map.nodes.some(n => n.key === 'vm1')).toBe(false)
    expect(filtered.map.nodes.some(n => n.key === 'alone')).toBe(false)
    expect(filtered.map.edges.every(e => !isFlowRelation(e.relation))).toBe(true)
  })
})
