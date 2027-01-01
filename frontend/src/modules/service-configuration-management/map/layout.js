// Cartographie de la CMDB (F19) : mise en page en trois tiers (verticale ou horizontale),
// analyse de propagation multi-pannes, voisinage (projecteur), plus court chemin et SPOF,
// sans dépendance externe, pour la carte (React Flow) comme pour la vue en tableau.

/** CAR-01 : les trois tiers, du haut vers le bas (ou de droite à gauche en horizontal). */
export const TIERS = [
  { tier: 2, label: 'Tier 2 — Métier' },
  { tier: 1, label: 'Tier 1 — Applications et données' },
  { tier: 0, label: 'Tier 0 — Infrastructure et composants techniques' },
]
export const tierLabel = t => TIERS.find(x => x.tier === t)?.label ?? ''

/**
 * CFG-05, CAR-03 : la panne de la cible touche la source (« dépend de », « se connecte à », relations des données) ;
 * sinon celle de la source touche la cible (« héberge », « fait partie de », « supporte » un service).
 */
const FROM_TARGET = ['Dépend de', 'Se connecte à', 'Possède', 'Lit', 'Écrit']
export const failureFlowsFromTarget = relation => FROM_TARGET.includes(relation)

/** Relations de flux réseau ou d'accès aux données (trait pointillé sur la carte). */
export const FLOW_RELATIONS = ['Se connecte à', 'Lit', 'Écrit']
export const isFlowRelation = relation => FLOW_RELATIONS.includes(relation)

/** Arête dans le sens de la propagation d'une panne : de ce qui tombe vers ce qui est touché. */
export const propagation = e => failureFlowsFromTarget(e.relation)
  ? { from: e.target, to: e.source } : { from: e.source, to: e.target }

export const NODE_WIDTH = 216
export const NODE_HEIGHT = 68
const GAP_X = 40
const GAP_Y = 40
const BAND_PADDING = 38
const BAND_COLLAPSED_V = 44
const BAND_COLLAPSED_H = 148
/** Écart vertical au-delà duquel une arête saute au moins une ligne (deux lignes voisines, même de deux tiers, sont plus proches). */
const LONG_EDGE = NODE_HEIGHT + 2 * BAND_PADDING + 4

/**
 * Points d'attache d'une arête (CAR-10), de ce qui tombe (`from`) vers ce qui est touché (`to`) :
 * - en vertical : haut/bas entre lignes voisines ; côté droit quand elle saute une ligne ; bas entre nœuds d'une même ligne ;
 * - en horizontal : droite/gauche entre colonnes, bas entre nœuds d'une même colonne.
 */
export function handlesFor(from, to, orientation = 'vertical') {
  if (orientation === 'horizontal') {
    const dx = to.x - from.x
    if (Math.abs(dx) < 10) return { source: 's-bottom', target: 't-bottom' }
    return dx > 0 ? { source: 's-right', target: 't-left' } : { source: 's-left', target: 't-right' }
  }
  const dy = to.y - from.y
  if (Math.abs(dy) > LONG_EDGE) return { source: 's-right', target: 't-right' }
  if (dy === 0) return { source: 's-bottom', target: 't-bottom' }
  return dy < 0 ? { source: 's-top', target: 't-bottom' } : { source: 's-bottom', target: 't-top' }
}

/** Nœuds par ligne dans un tier : au-delà, le tier s'étend sur plusieurs lignes. */
export const PER_ROW = 10

const byText = (a, b) => (a.distance ?? 0) - (b.distance ?? 0) || (a.reference || a.title).localeCompare(b.reference || b.title, 'fr')

/**
 * Niveau d'un nœud dans son tier : ce dont un autre nœud du même tier dépend se place en dessous de lui
 * (les données sous l'application qui les lit, l'hôte sous la machine qu'il héberge). 0 en haut ; un
 * cycle s'arrête au nombre de nœuds du tier.
 */
function levels(row, edges) {
  const keys = new Set(row.map(n => n.key))
  const below = new Map(row.map(n => [n.key, []]))   // consommateur → fournisseurs du même tier
  for (const e of edges) {
    const { from, to } = propagation(e)
    if (keys.has(from) && keys.has(to) && from !== to) below.get(to).push(from)
  }
  const level = new Map(row.map(n => [n.key, 0]))
  for (let i = 0; i < row.length; i++) {
    let changed = false
    for (const [consumer, providers] of below)
      for (const p of providers)
        if (level.get(p) < level.get(consumer) + 1 && level.get(consumer) + 1 < row.length) { level.set(p, level.get(consumer) + 1); changed = true }
    if (!changed) break
  }
  return level
}

/**
 * Positions des nœuds : un tier par bande (vertical de haut en bas, ou horizontal de gauche à droite).
 * Dans un tier, une sous-ligne par niveau (voir `levels`), coupée à PER_ROW. Quatre passes
 * barycentriques alternées (haut→bas puis bas→haut) réduisent les croisements d'arêtes.
 * Renvoie { positions: { clé: { x, y } }, bands: [{ tier, label, x, y, width, height, collapsed, count }], width, height }.
 */
export function layout(nodes, edges, options = {}) {
  const { orientation = 'vertical', collapsedTiers = null, tierCounts = null } = options
  const isCollapsed = tier => !!collapsedTiers?.has(tier)
  const neighbours = new Map(nodes.map(n => [n.key, []]))
  for (const e of edges) {
    neighbours.get(e.source)?.push(e.target)
    neighbours.get(e.target)?.push(e.source)
  }
  const tiers = TIERS.map(({ tier, label }) => {
    const collapsed = isCollapsed(tier)
    const row = collapsed ? [] : nodes.filter(n => n.tier === tier).sort(byText)
    const count = tierCounts?.get(tier) ?? nodes.filter(n => n.tier === tier).length
    const level = levels(row, edges)
    const depth = Math.max(0, ...level.values())
    const lines = []
    for (let l = 0; l <= depth; l++) {
      const at = row.filter(n => level.get(n.key) === l)
      for (let i = 0; i < at.length; i += PER_ROW) lines.push(at.slice(i, i + PER_ROW))
    }
    return { tier, label, collapsed, count, lines: lines.length ? lines : [[]] }
  })

  const order = new Map()
  const allLines = tiers.flatMap(t => t.lines)
  allLines.forEach(line => line.forEach((n, i) => order.set(n.key, i)))
  const barycentre = n => {
    const others = (neighbours.get(n.key) ?? []).filter(k => order.has(k))
    return others.length ? others.reduce((s, k) => s + order.get(k), 0) / others.length : order.get(n.key)
  }
  for (let pass = 0; pass < 4; pass++) {
    const seq = pass % 2 === 0 ? allLines : [...allLines].reverse()
    for (const line of seq) {
      const scored = line.map(n => ({ n, score: barycentre(n) }))
      scored.sort((a, b) => a.score - b.score || byText(a.n, b.n))
      scored.forEach(({ n }, i) => { line[i] = n; order.set(n.key, i) })
    }
  }

  const positions = {}
  const bands = []

  if (orientation === 'horizontal') {
    // Gauche -> Droite : Tier 0 (Infra) -> Tier 1 (Apps) -> Tier 2 (Métier)
    const hTiers = [...tiers].reverse()
    const tallest = Math.max(1, ...allLines.map(l => l.length))
    const height = BAND_PADDING * 2 + tallest * NODE_HEIGHT + (tallest - 1) * GAP_Y
    let x = 0
    for (const { tier, label, collapsed, count, lines } of hTiers) {
      const cols = lines.length
      const width = collapsed ? BAND_COLLAPSED_H : BAND_PADDING * 2 + cols * NODE_WIDTH + (cols - 1) * GAP_X
      if (!collapsed) {
        lines.forEach((line, c) => {
          const colIdx = cols - 1 - c
          const offset = (height - (line.length * (NODE_HEIGHT + GAP_Y) - GAP_Y)) / 2
          line.forEach((n, i) => {
            positions[n.key] = { x: x + BAND_PADDING + colIdx * (NODE_WIDTH + GAP_X), y: offset + i * (NODE_HEIGHT + GAP_Y) }
          })
        })
      }
      bands.push({ tier, label, x, y: 0, width, height, collapsed, count })
      x += width + 16
    }
    return { positions, bands, width: Math.max(NODE_WIDTH, x - 16), height }
  }

  const widest = Math.max(1, ...allLines.map(l => l.length))
  const width = widest * (NODE_WIDTH + GAP_X) - GAP_X
  let y = 0
  for (const { tier, label, collapsed, count, lines } of tiers) {
    const height = collapsed ? BAND_COLLAPSED_V : BAND_PADDING * 2 + lines.length * NODE_HEIGHT + (lines.length - 1) * GAP_Y
    if (!collapsed) {
      lines.forEach((line, l) => {
        const offset = (width - (line.length * (NODE_WIDTH + GAP_X) - GAP_X)) / 2
        line.forEach((n, i) => {
          positions[n.key] = { x: offset + i * (NODE_WIDTH + GAP_X), y: y + BAND_PADDING + l * (NODE_HEIGHT + GAP_Y) }
        })
      })
    }
    bands.push({ tier, label, x: -60, y, width: width + 120, height, collapsed, count })
    y += height
  }
  return { positions, bands, width, height: y }
}

/** Adjacence orientée (sens panne : `out` vers l'aval, `inc` vers l'amont) et non orientée (`undir`). */
export function adjacency(map) {
  const out = new Map(map.nodes.map(n => [n.key, []]))
  const inc = new Map(map.nodes.map(n => [n.key, []]))
  const undir = new Map(map.nodes.map(n => [n.key, []]))
  map.edges.forEach((e, i) => {
    const { from, to } = propagation(e)
    if (!out.has(from) || !out.has(to)) return
    out.get(from).push({ key: to, i, relation: e.relation })
    inc.get(to).push({ key: from, i, relation: e.relation })
    undir.get(from).push({ key: to, i })
    undir.get(to).push({ key: from, i })
  })
  return { out, inc, undir }
}

/** Degrés entrants (causes amont) et sortants (impacts aval) de chaque nœud. */
export function nodeDegrees(map) {
  const { out, inc } = adjacency(map)
  const deg = new Map()
  for (const n of map.nodes) deg.set(n.key, { up: inc.get(n.key)?.length ?? 0, down: out.get(n.key)?.length ?? 0 })
  return deg
}

/**
 * CAR-12 : ce que touche la panne simultanée d'un ou plusieurs nœuds — de proche en proche,
 * dans le sens de la propagation. Renvoie :
 * - `nodes` : Set des clés touchées (hors nœuds en panne eux-mêmes),
 * - `edges` : Set des indices d'arêtes parcourues,
 * - `distances` : Map clé → distance d'impact (0 pour les sources en panne, 1 direct, 2+ indirect).
 */
export function touchedByMany(map, keys) {
  const sources = new Set(Array.isArray(keys) ? keys : keys instanceof Set ? keys : keys ? [keys] : [])
  const out = new Map()
  map.edges.forEach((e, i) => {
    const { from, to } = propagation(e)
    if (!out.has(from)) out.set(from, [])
    out.get(from).push({ to, i })
  })
  const nodes = new Set(), edges = new Set(), distances = new Map(), queue = []
  for (const k of sources) { distances.set(k, 0); queue.push(k) }
  while (queue.length) {
    const current = queue.shift()
    const d = distances.get(current)
    for (const { to, i } of out.get(current) ?? []) {
      edges.add(i)
      if (!distances.has(to)) {
        distances.set(to, d + 1)
        if (!sources.has(to)) nodes.add(to)
        queue.push(to)
      }
    }
  }
  return { nodes, edges, distances }
}

/** CAR-12 : panne d'un seul nœud (compatibilité ascendante). */
export const touchedBy = (map, key) => touchedByMany(map, key ? [key] : [])

/** Mode Projecteur : chaîne amont, aval ou complète autour d'un nœud. */
export function neighborhood(map, key, direction = 'both') {
  if (!key || direction === 'none') return null
  const { out, inc } = adjacency(map)
  const nodes = new Set([key])
  const edges = new Set()
  const walk = adj => {
    const queue = [key], seen = new Set([key])
    while (queue.length) {
      const cur = queue.shift()
      for (const { key: next, i } of adj.get(cur) ?? []) {
        edges.add(i)
        nodes.add(next)
        if (!seen.has(next)) { seen.add(next); queue.push(next) }
      }
    }
  }
  if (direction === 'both' || direction === 'downstream') walk(out)
  if (direction === 'both' || direction === 'upstream') walk(inc)
  return { nodes, edges }
}

/** Plus court chemin (non orienté) entre deux éléments A et B de la carte. */
export function shortestPath(map, startKey, endKey) {
  if (!startKey || !endKey || startKey === endKey) return null
  const { undir } = adjacency(map)
  if (!undir.has(startKey) || !undir.has(endKey)) return { found: false, nodes: new Set(), edges: new Set() }
  const prev = new Map([[startKey, null]])
  const queue = [startKey]
  while (queue.length) {
    const cur = queue.shift()
    if (cur === endKey) break
    for (const { key: next, i } of undir.get(cur) ?? []) {
      if (!prev.has(next)) { prev.set(next, { key: cur, i }); queue.push(next) }
    }
  }
  if (!prev.has(endKey)) return { found: false, nodes: new Set(), edges: new Set() }
  const nodes = new Set([endKey])
  const edges = new Set()
  let cur = endKey
  while (prev.get(cur)) {
    const step = prev.get(cur)
    nodes.add(step.key)
    edges.add(step.i)
    cur = step.key
  }
  return { found: true, nodes, edges }
}

/**
 * Détection des points uniques de défaillance (SPOF) : CI non masqué dont la panne touche
 * au moins 2 services, ou au moins 1 service critique avec 2+ éléments touchés au total.
 * Renvoie une Map clé → liste des services impactés.
 */
export function detectSpofs(map) {
  const byKey = new Map(map.nodes.map(n => [n.key, n]))
  const spofs = new Map()
  for (const n of map.nodes) {
    if (n.kind === 'service' || n.hidden) continue
    const { nodes } = touchedBy(map, n.key)
    if (nodes.size === 0) continue
    const services = [...nodes].map(k => byKey.get(k)).filter(x => x?.kind === 'service')
    const hasCrit = services.some(s => s.criticality === 'Critique' || s.criticality === 'Élevée')
    if (services.length >= 2 || (hasCrit && nodes.size >= 2)) spofs.set(n.key, services)
  }
  return spofs
}

/**
 * Groupes repliables automatiques : un hôte portant au moins `minChildren` CI hébergés (`Héberge`)
 * qui n'ont pas d'autre relation vers le bas (feuilles d'hébergement) peut replier ces enfants.
 * Renvoie Map<hostKey, Set<childKey>>.
 */
export function foldableClusters(map, minChildren = 4) {
  const hostedBy = new Map()
  const otherDeps = new Set()
  for (const e of map.edges) {
    if (e.relation === 'Héberge') {
      if (!hostedBy.has(e.source)) hostedBy.set(e.source, [])
      hostedBy.get(e.source).push(e.target)
    } else {
      otherDeps.add(e.source); otherDeps.add(e.target)
    }
  }
  const byKey = new Map(map.nodes.map(n => [n.key, n]))
  const clusters = new Map()
  for (const [host, targets] of hostedBy) {
    const leaves = targets.filter(t => byKey.has(t) && !byKey.get(t).hidden && !hostedBy.has(t) && !otherDeps.has(t))
    if (leaves.length >= minChildren) clusters.set(host, new Set(leaves))
  }
  return clusters
}

/**
 * Filtre local d'affichage (famille de relations, éléments isolés, tiers repliés, clusters repliés)
 * sans rappeler l'API. Garde le compte exact d'isolés et de nœuds par tier.
 */
export function filterMap(map, { relationKind = '', hideIsolated = false, collapsedTiers = null, collapsedClusters = null } = {}) {
  const clusters = foldableClusters(map)
  const hiddenByCluster = new Set()
  const clusterSizes = new Map()
  for (const [host, children] of clusters) {
    clusterSizes.set(host, children.size)
    if (collapsedClusters?.has(host)) for (const c of children) hiddenByCluster.add(c)
  }

  let edges = map.edges
  if (relationKind === 'structure') edges = edges.filter(e => !isFlowRelation(e.relation))
  else if (relationKind === 'flow') edges = edges.filter(e => isFlowRelation(e.relation))

  const baseNodes = map.nodes.filter(n => !hiddenByCluster.has(n.key))
  const baseKeys = new Set(baseNodes.map(n => n.key))
  edges = edges.filter(e => baseKeys.has(e.source) && baseKeys.has(e.target))

  const linked = new Set()
  for (const e of edges) { linked.add(e.source); linked.add(e.target) }
  const isolatedCount = baseNodes.filter(n => !linked.has(n.key)).length

  const afterIsolated = hideIsolated ? baseNodes.filter(n => linked.has(n.key)) : baseNodes
  const tierCounts = new Map(TIERS.map(t => [t.tier, afterIsolated.filter(n => n.tier === t.tier).length]))

  const nodes = collapsedTiers?.size ? afterIsolated.filter(n => !collapsedTiers.has(n.tier)) : afterIsolated
  const visibleKeys = new Set(nodes.map(n => n.key))
  const visibleEdges = edges.filter(e => visibleKeys.has(e.source) && visibleKeys.has(e.target))

  return {
    map: { ...map, nodes, edges: visibleEdges },
    isolatedCount,
    tierCounts,
    clusterSizes,
  }
}

/** CAR-11 : lignes de la vue en tableau — une par relation, puis les nœuds sans relation. */
export function tableRows(map) {
  const byKey = new Map(map.nodes.map(n => [n.key, n]))
  const linked = new Set()
  const rows = map.edges.map(e => {
    linked.add(e.source); linked.add(e.target)
    const s = byKey.get(e.source), t = byKey.get(e.target)
    return { tier: s?.tier, node: s, relation: e.relation, other: t, distance: s?.distance }
  })
  for (const n of map.nodes) if (!linked.has(n.key)) rows.push({ tier: n.tier, node: n, relation: '', other: null, distance: n.distance })
  return rows.sort((a, b) => b.tier - a.tier || (a.distance ?? 0) - (b.distance ?? 0)
    || (a.node?.reference || a.node?.title || '').localeCompare(b.node?.reference || b.node?.title || '', 'fr'))
}

/** Libellé d'un nœud : sa référence et son titre ; un CI d'un autre périmètre n'est pas décrit (CAR-08). */
export const nodeName = n => !n ? '' : n.hidden ? n.title : `${n.reference} ${n.title}`

/** Lien vers la fiche d'un nœud, ou null pour un CI d'un autre périmètre. */
export const nodeHref = n => !n || n.hidden ? null : n.kind === 'service' ? `/services/${n.id}` : `/configuration/${n.id}`
