// Export de la carte en SVG (CAR-10) : dessiné depuis les positions calculées, et non copié de l'écran, qui ne
// contient que les éléments visibles. Le fichier se lit seul : ni police, ni feuille de style, ni image externe.
import { NODE_WIDTH, NODE_HEIGHT } from './layout'

const MARGIN = 24
const escape = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c])
  // Un caractère de contrôle rendrait le fichier illisible (XML 1.0).
  // eslint-disable-next-line no-control-regex
  .replace(/[\u0000-\u0008\u000b\u000c\u000e-\u001f\ufffe\uffff]/g, '')
const cut = (s, max) => (s.length > max ? s.slice(0, max - 1) + '…' : s)

/** Point d'attache d'un côté de la brique, et la direction par laquelle l'arête en sort. */
const anchor = ({ x, y }, side) => ({
  top: { x: x + NODE_WIDTH / 2, y, dx: 0, dy: -1 },
  bottom: { x: x + NODE_WIDTH / 2, y: y + NODE_HEIGHT, dx: 0, dy: 1 },
  left: { x, y: y + NODE_HEIGHT / 2, dx: -1, dy: 0 },
  right: { x: x + NODE_WIDTH, y: y + NODE_HEIGHT / 2, dx: 1, dy: 0 },
})[side]

/** Tracé d'une arête : en équerre à droite de la colonne (`offset`), sinon une courbe entre les deux côtés. */
export function edgePath(from, to, sourceHandle, targetHandle, offset) {
  const a = anchor(from, sourceHandle.slice(2)), b = anchor(to, targetHandle.slice(2))
  if (offset != null) {
    const x = Math.max(a.x, b.x) + offset
    return { d: `M${a.x},${a.y} H${x} V${b.y} H${b.x}`, x, y: (a.y + b.y) / 2, right: x }
  }
  const bend = Math.max(20, Math.hypot(b.x - a.x, b.y - a.y) / 3)
  return {
    d: `M${a.x},${a.y} C${a.x + a.dx * bend},${a.y + a.dy * bend} ${b.x + b.dx * bend},${b.y + b.dy * bend} ${b.x},${b.y}`,
    x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 + (a.dy === b.dy ? a.dy * bend * 0.75 : 0), right: Math.max(a.x, b.x),
  }
}

/** Jetons du thème lus par l'export : il reprend les couleurs affichées, claires ou sombres (ADR-0005). */
export const COLOR_TOKENS = ['--bg-app', '--bg-surface', '--border-default', '--border-strong', '--text-primary', '--text-secondary',
  '--accent-blue', '--accent-teal', '--accent-red', '--accent-amber']

/**
 * La carte affichée, en entier : `nodes` et `edges` de React Flow (positions, états), `bands` de la mise en page,
 * `colors` les valeurs de COLOR_TOKENS, `labels` pour écrire la relation de toutes les arêtes.
 */
export function mapSvg({ nodes, edges, bands, colors, labels = false }) {
  const c = name => escape(colors[name] || 'gray')
  const items = nodes.filter(n => n.type === 'cmdb')
  const at = new Map(items.map(n => [n.id, n.position]))
  const paths = edges.filter(e => at.has(e.source) && at.has(e.target))
    .map(e => ({ e, cls: e.className ?? '', p: edgePath(at.get(e.source), at.get(e.target), e.sourceHandle, e.targetHandle, e.pathOptions?.offset) }))
  const xs = [...bands.map(b => b.x), ...items.map(n => n.position.x)]
  const ys = [...bands.map(b => b.y), ...items.map(n => n.position.y)]
  const rights = [...bands.map(b => b.x + b.width), ...items.map(n => n.position.x + NODE_WIDTH), ...paths.map(({ p }) => p.right)]
  const bottoms = [...bands.map(b => b.y + b.height), ...items.map(n => n.position.y + NODE_HEIGHT)]
  const x0 = Math.min(...xs) - MARGIN, y0 = Math.min(...ys) - MARGIN
  const w = Math.ceil(Math.max(...rights) + MARGIN - x0), h = Math.ceil(Math.max(...bottoms) + MARGIN - y0)

  const edgeColor = cls => cls.includes('is-touched') ? '--accent-red' : cls.includes('is-shortest') ? '--accent-teal'
    : cls.includes('is-focus') ? '--accent-blue' : '--border-strong'
  const used = [...new Set(paths.map(({ cls }) => edgeColor(cls)))]
  const out = [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${x0} ${y0} ${w} ${h}" font-family="sans-serif">`,
    '<title>Carte de la CMDB</title>',
    `<defs>${used.map(t => `<marker id="fleche${t}" viewBox="0 0 8 8" refX="8" refY="4" markerWidth="8" markerHeight="8" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L8,4 L0,8 z" fill="${c(t)}"/></marker>`).join('')}</defs>`,
    `<rect x="${x0}" y="${y0}" width="${w}" height="${h}" fill="${c('--bg-app')}"/>`,
  ]
  for (const b of bands) {
    out.push(`<rect x="${b.x}" y="${b.y}" width="${b.width}" height="${b.height}" rx="4" fill="none" stroke="${c('--border-default')}" stroke-dasharray="4 4"/>`)
    out.push(`<text x="${b.x + 12}" y="${b.y + 20}" font-size="12" font-weight="600" fill="${c('--text-secondary')}">${escape(cut(`${b.label} (${b.count})`, Math.max(8, Math.floor((b.width - 24) / 6.8))))}</text>`)
  }
  for (const { cls, p } of paths) {
    const t = edgeColor(cls)
    out.push(`<path d="${p.d}" fill="none" stroke="${c(t)}" stroke-width="${t === '--border-strong' ? 1 : 2.4}"${cls.includes('is-flow') ? ' stroke-dasharray="5 4"' : ''}${cls.includes('is-dim') ? ' opacity="0.16"' : ''} marker-end="url(#fleche${t})"/>`)
  }
  for (const { id, position: { x, y }, data } of items) {
    const n = data.node
    const border = data.failing || (data.touched && data.impactDist === 1) ? '--accent-red' : data.touched || data.criticalHighlight ? '--accent-amber'
      : data.inShortest ? '--accent-teal' : data.selected ? '--accent-blue' : '--border-default'
    const side = n.hidden ? '--border-strong' : n.status === 'Hors service' ? '--accent-red' : n.kind === 'service' ? '--accent-teal' : '--accent-blue'
    const badge = data.failing ? 'PANNE' : data.touched ? `+${data.impactDist}` : data.criticalHighlight ? 'Critique' : ''
    const name = n.hidden ? n.title : `${n.reference} · ${n.title}`
    const meta = n.hidden ? '' : [n.status, n.criticality].filter(Boolean).join(' · ')
    out.push(`<g data-key="${escape(id)}"${data.dimmed ? ' opacity="0.2"' : ''}><title>${escape(name)}</title>`
      + `<rect x="${x}" y="${y}" width="${NODE_WIDTH}" height="${NODE_HEIGHT}" rx="4" fill="${c('--bg-surface')}" stroke="${c(border)}" stroke-width="${border === '--border-default' ? 1 : 2.5}"${n.hidden ? ' stroke-dasharray="4 3"' : ''}/>`
      + `<rect x="${x}" y="${y}" width="4" height="${NODE_HEIGHT}" fill="${c(side)}"/>`
      + `<text x="${x + 14}" y="${y + 19}" font-size="10" fill="${c('--text-secondary')}">${escape((n.kind === 'service' ? 'Service' : n.ciType ?? '').toUpperCase())}</text>`
      + `<text x="${x + 14}" y="${y + 37}" font-size="12" font-weight="600" fill="${c('--text-primary')}">${escape(cut(name, 28))}</text>`
      + `<text x="${x + 14}" y="${y + 55}" font-size="11" fill="${c('--text-secondary')}">${escape(cut(meta, 24))}</text>`
      + (badge ? `<text x="${x + NODE_WIDTH - 8}" y="${y + 19}" font-size="11" font-weight="700" text-anchor="end" fill="${c(border)}">${badge}</text>` : '')
      + (data.incoherent ? `<text x="${x + NODE_WIDTH - 8}" y="${y + 55}" font-size="13" font-weight="700" text-anchor="end" fill="${c('--accent-amber')}">!</text>` : '')
      + '</g>')
  }
  // Les libellés en dernier : ils restent lisibles par-dessus les traits.
  for (const { e, cls, p } of paths) {
    if (!labels && !cls.includes('is-active')) continue
    const width = e.label.length * 5.6 + 8
    out.push(`<rect x="${p.x - width / 2}" y="${p.y - 8}" width="${width}" height="15" rx="2" fill="${c('--bg-surface')}"/>`
      + `<text x="${p.x}" y="${p.y + 3}" font-size="10" text-anchor="middle" fill="${c('--text-secondary')}">${escape(e.label)}</text>`)
  }
  out.push('</svg>')
  return out.join('\n')
}
