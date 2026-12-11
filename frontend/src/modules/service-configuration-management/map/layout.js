// Cartographie de la CMDB (F19) : mise en page en trois tiers, sans dépendance, pour la carte
// (React Flow) comme pour la vue en tableau.

/** CAR-01 : les trois tiers, du haut vers le bas. */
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

/** Arête dans le sens de la propagation d'une panne : de ce qui tombe vers ce qui est touché. */
export const propagation = e => failureFlowsFromTarget(e.relation)
  ? { from: e.target, to: e.source } : { from: e.source, to: e.target }

export const NODE_WIDTH = 210
export const NODE_HEIGHT = 64
const GAP_X = 40
const GAP_Y = 40
const BAND_PADDING = 36
/** Écart vertical au-delà duquel une arête saute au moins une ligne (deux lignes voisines, même de deux tiers, sont plus proches). */
const LONG_EDGE = NODE_HEIGHT + 2 * BAND_PADDING + 4

/**
 * Points d'attache d'une arête (CAR-10), de ce qui tombe (`from`) vers ce qui est touché (`to`) : vers le haut ou le bas
 * entre deux lignes voisines ; par le côté droit quand elle saute une ligne, pour ne pas traverser les nœuds entre les deux ;
 * par le bas entre deux nœuds d'une même ligne.
 */
export function handlesFor(from, to) {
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
 * Positions des nœuds : un tier par bande, de haut en bas (CAR-01) ; dans un tier, une sous-ligne par
 * niveau (voir `levels`), et au-delà de PER_ROW nœuds, plusieurs lignes. Dans une ligne, les nœuds sont
 * rangés au barycentre de leurs voisins (deux passes), pour croiser moins d'arêtes.
 * Renvoie { positions: { clé: { x, y } }, bands: [{ tier, label, y, height }], width }.
 */
export function layout(nodes, edges) {
  const neighbours = new Map(nodes.map(n => [n.key, []]))
  for (const e of edges) {
    neighbours.get(e.source)?.push(e.target)
    neighbours.get(e.target)?.push(e.source)
  }
  // Lignes de chaque tier : par niveau, puis coupées à PER_ROW.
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
 * CAR-12 : ce que touche la panne d'un nœud, sur la carte — de proche en proche, dans le sens de la propagation.
 * Renvoie { nodes: Set des clés touchées (sans le nœud lui-même), edges: Set des indices d'arêtes parcourues }.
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
