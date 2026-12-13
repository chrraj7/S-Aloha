// CMDB map (F19): layout in three tiers, without a dependency, for the map
// (React Flow) as well as for the table view.

/** CAR-01: the three tiers, from top to bottom. */
export const TIERS = [
  { tier: 2, label: 'Tier 2 — Business' },
  { tier: 1, label: 'Tier 1 — Applications and data' },
  { tier: 0, label: 'Tier 0 — Infrastructure and technical components' },
]
export const tierLabel = t => TIERS.find(x => x.tier === t)?.label ?? ''

/**
 * CFG-05, CAR-03: the failure of the target affects the source ("Depends on", "Connects to", data relationships);
 * otherwise that of the source affects the target ("Hosts", "Part of", "supports" a service).
 */
const FROM_TARGET = ['Depends on', 'Connects to', 'Owns', 'Reads', 'Writes']
export const failureFlowsFromTarget = relation => FROM_TARGET.includes(relation)

/** Edge in the direction of a failure's spread: from what fails to what is affected. */
export const propagation = e => failureFlowsFromTarget(e.relation)
  ? { from: e.target, to: e.source } : { from: e.source, to: e.target }

export const NODE_WIDTH = 210
export const NODE_HEIGHT = 64
const GAP_X = 40
const GAP_Y = 40
const BAND_PADDING = 36
/** Vertical gap beyond which an edge skips at least one row (two neighbouring rows, even from two tiers, are closer). */
const LONG_EDGE = NODE_HEIGHT + 2 * BAND_PADDING + 4

/**
 * Attachment points of an edge (CAR-10), from what fails (`from`) to what is affected (`to`): up or down
 * between two neighbouring rows; through the right side when it skips a row, so as not to cross the nodes in between;
 * through the bottom between two nodes of the same row.
 */
export function handlesFor(from, to) {
  const dy = to.y - from.y
  if (Math.abs(dy) > LONG_EDGE) return { source: 's-right', target: 't-right' }
  if (dy === 0) return { source: 's-bottom', target: 't-bottom' }
  return dy < 0 ? { source: 's-top', target: 't-bottom' } : { source: 's-bottom', target: 't-top' }
}

/** Nodes per row in a tier: beyond that, the tier spreads over several rows. */
export const PER_ROW = 10

const byText = (a, b) => (a.distance ?? 0) - (b.distance ?? 0) || (a.reference || a.title).localeCompare(b.reference || b.title, 'fr')

/**
 * Level of a node in its tier: what another node of the same tier depends on is placed below it
 * (the data below the application that reads it, the host below the machine it hosts). 0 at the top; a
 * cycle stops at the number of nodes in the tier.
 */
function levels(row, edges) {
  const keys = new Set(row.map(n => n.key))
  const below = new Map(row.map(n => [n.key, []]))   // consumer → suppliers of the same tier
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
 * Node positions: one tier per band, from top to bottom (CAR-01); within a tier, one sub-row per
 * level (see `levels`), and beyond PER_ROW nodes, several rows. Within a row, the nodes are
 * placed at the barycentre of their neighbours (two passes), to cross fewer edges.
 * Returns { positions: { key: { x, y } }, bands: [{ tier, label, y, height }], width }.
 */
export function layout(nodes, edges) {
  const neighbours = new Map(nodes.map(n => [n.key, []]))
  for (const e of edges) {
    neighbours.get(e.source)?.push(e.target)
    neighbours.get(e.target)?.push(e.source)
  }
  // Rows of each tier: by level, then cut at PER_ROW.
  const tiers = TIERS.map(({ tier, label }) => {
    const row = nodes.filter(n => n.tier === tier).sort(byText)
    const level = levels(row, edges)
    const depth = Math.max(0, ...level.values())
    const lines = []
    for (let l = 0; l <= depth; l++) {
      const at = row.filter(n => level.get(n.key) === l)
      for (let i = 0; i < at.length; i += PER_ROW) lines.push(at.slice(i, i + PER_ROW))
    }
    return { tier, label, lines: lines.length ? lines : [[]] }
  })
  const order = new Map()
  const allLines = tiers.flatMap(t => t.lines)
  allLines.forEach(line => line.forEach((n, i) => order.set(n.key, i)))
  const barycentre = n => {
    const others = neighbours.get(n.key).filter(k => order.has(k))
    return others.length ? others.reduce((s, k) => s + order.get(k), 0) / others.length : order.get(n.key)
  }
  for (let pass = 0; pass < 2; pass++) {
    for (const line of allLines) {
      const scored = line.map(n => ({ n, score: barycentre(n) }))
      scored.sort((a, b) => a.score - b.score || byText(a.n, b.n))
      scored.forEach(({ n }, i) => { line[i] = n; order.set(n.key, i) })
    }
  }

  const widest = Math.max(1, ...allLines.map(l => l.length))
  const width = widest * (NODE_WIDTH + GAP_X) - GAP_X
  const positions = {}
  const bands = []
  let y = 0
  for (const { tier, label, lines } of tiers) {
    const height = BAND_PADDING * 2 + lines.length * NODE_HEIGHT + (lines.length - 1) * GAP_Y
    lines.forEach((line, l) => {
      const offset = (width - (line.length * (NODE_WIDTH + GAP_X) - GAP_X)) / 2
      line.forEach((n, i) => {
        positions[n.key] = { x: offset + i * (NODE_WIDTH + GAP_X), y: y + BAND_PADDING + l * (NODE_HEIGHT + GAP_Y) }
      })
    })
    bands.push({ tier, label, y, height })
    y += height
  }
  return { positions, bands, width }
}

/**
 * CAR-12: what the failure of a node affects, on the map — step by step, in the direction of the spread.
 * Returns { nodes: Set of the affected keys (without the node itself), edges: Set of the indices of the edges traversed }.
 */
export function touchedBy(map, key) {
  const out = new Map()
  map.edges.forEach((e, i) => {
    const { from, to } = propagation(e)
    if (!out.has(from)) out.set(from, [])
    out.get(from).push({ to, i })
  })
  const nodes = new Set(), edges = new Set(), queue = [key]
  while (queue.length) {
    const current = queue.shift()
    for (const { to, i } of out.get(current) ?? []) {
      edges.add(i)
      if (to !== key && !nodes.has(to)) { nodes.add(to); queue.push(to) }
    }
  }
  return { nodes, edges }
}

/** CAR-11: rows of the table view — one per relationship, then the nodes without a relationship. */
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

/** Label of a node: its reference and its title; a CI from another perimeter is not described (CAR-08). */
export const nodeName = n => !n ? '' : n.hidden ? n.title : `${n.reference} ${n.title}`

/** Link to the record of a node, or null for a CI from another perimeter. */
export const nodeHref = n => !n || n.hidden ? null : n.kind === 'service' ? `/services/${n.id}` : `/configuration/${n.id}`
