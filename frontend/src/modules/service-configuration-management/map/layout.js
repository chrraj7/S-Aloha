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
/** Nœuds par ligne dans un tier : au-delà, le tier s'étend sur plusieurs lignes. */
export const PER_ROW = 10

const byText = (a, b) => (a.distance ?? 0) - (b.distance ?? 0) || (a.reference || a.title).localeCompare(b.reference || b.title, 'fr')

/**
 * Positions des nœuds : un tier par bande, de haut en bas ; dans un tier, les nœuds sont rangés au
 * barycentre de leurs voisins des autres tiers (deux passes), pour croiser moins d'arêtes.
 * Renvoie { positions: { clé: { x, y } }, bands: [{ tier, label, y, height }], width }.
 */
export function layout(nodes, edges) {
  const neighbours = new Map(nodes.map(n => [n.key, []]))
  for (const e of edges) {
    neighbours.get(e.source)?.push(e.target)
    neighbours.get(e.target)?.push(e.source)
  }
  const order = new Map()
  const rows = TIERS.map(({ tier }) => nodes.filter(n => n.tier === tier).sort(byText))
  rows.forEach(row => row.forEach((n, i) => order.set(n.key, i)))
  const barycentre = n => {
    const others = neighbours.get(n.key).filter(k => order.has(k))
    return others.length ? others.reduce((s, k) => s + order.get(k), 0) / others.length : order.get(n.key)
  }
  for (let pass = 0; pass < 2; pass++) {
    for (const row of rows) {
      const scored = row.map(n => ({ n, score: barycentre(n) }))
      scored.sort((a, b) => a.score - b.score || byText(a.n, b.n))
      scored.forEach(({ n }, i) => { row[i] = n; order.set(n.key, i) })
    }
  }

  const widest = Math.max(1, ...rows.map(r => Math.min(r.length, PER_ROW)))
  const width = widest * (NODE_WIDTH + GAP_X) - GAP_X
  const positions = {}
  const bands = []
  let y = 0
  TIERS.forEach(({ tier, label }, t) => {
    const row = rows[t]
    const lines = Math.max(1, Math.ceil(row.length / PER_ROW))
    const height = BAND_PADDING * 2 + lines * NODE_HEIGHT + (lines - 1) * GAP_Y
    row.forEach((n, i) => {
      const line = Math.floor(i / PER_ROW)
      const inLine = Math.min(PER_ROW, row.length - line * PER_ROW)
      const offset = (width - (inLine * (NODE_WIDTH + GAP_X) - GAP_X)) / 2
      positions[n.key] = {
        x: offset + (i % PER_ROW) * (NODE_WIDTH + GAP_X),
        y: y + BAND_PADDING + line * (NODE_HEIGHT + GAP_Y),
      }
    })
    bands.push({ tier, label, y, height })
    y += height
  })
  return { positions, bands, width }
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
