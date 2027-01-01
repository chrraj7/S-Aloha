import { describe, expect, it } from 'vitest'
import { edgePath, mapSvg } from './exportSvg'

const node = (id, x, y, extra = {}, data = {}) => ({ id, type: 'cmdb', position: { x, y },
  data: { node: { key: id, kind: 'ci', ciType: 'Serveur', reference: id.toUpperCase(), title: 'Titre ' + id, status: 'En service', criticality: 'Majeure', hidden: false, ...extra }, ...data } })
const bands = [{ tier: 0, label: 'Tier 0 — Infrastructure', x: -60, y: 0, width: 600, height: 400, count: 3 }]
const edge = (source, target, extra = {}) => ({ source, target, label: 'Héberge', sourceHandle: 's-top', targetHandle: 't-bottom', ...extra })
const parse = svg => new DOMParser().parseFromString(svg, 'image/svg+xml')

describe('cartographie — export SVG (CAR-10)', () => {
  it('écrit tous les éléments, les bandes et les relations, et reste un XML valide', () => {
    const doc = parse(mapSvg({ bands, colors: { '--bg-app': '#fff' }, edges: [edge('a', 'b')],
      nodes: [{ id: 'band:0', type: 'band', position: { x: 0, y: 0 }, data: {} }, node('a', 0, 200, { title: '<script>alert("1")</script> & Cie\u0001' }), node('b', 0, 20), node('c', 5000, 20)] }))
    expect(doc.querySelector('parsererror')).toBeNull()
    expect([...doc.querySelectorAll('g[data-key]')].map(g => g.getAttribute('data-key'))).toEqual(['a', 'b', 'c'])
    expect(doc.querySelectorAll('path[marker-end]')).toHaveLength(1)
    expect(doc.querySelector('script')).toBeNull()
    expect(doc.querySelector('g[data-key="a"] title').textContent).toBe('A · <script>alert("1")</script> & Cie')
    expect(doc.documentElement.textContent).toContain('Tier 0 — Infrastructure (3)')
    // Un élément loin à droite, hors de l'écran, tient dans le cadre.
    const [x, , w] = doc.documentElement.getAttribute('viewBox').split(' ').map(Number)
    expect(x + w).toBeGreaterThan(5000 + 216)
  })

  it('reprend les états affichés, et les libellés des arêtes actives ou de toutes', () => {
    const args = { bands, colors: { '--accent-red': '#c00' }, nodes: [node('a', 0, 200, {}, { failing: true }), node('b', 0, 20, {}, { touched: true, impactDist: 1 })], edges: [edge('a', 'b')] }
    expect(mapSvg(args)).toContain('>PANNE<')
    expect(mapSvg(args)).toContain('>+1<')
    expect(mapSvg(args)).not.toContain('>Héberge<')
    expect(mapSvg({ ...args, labels: true })).toContain('>Héberge<')
    const active = mapSvg({ ...args, edges: [edge('a', 'b', { className: 'is-touched is-active' })] })
    expect(active).toContain('>Héberge<')
    expect(active).toContain('stroke="#c00" stroke-width="2.4"')
  })

  it('ne décrit pas un CI d’un autre périmètre (CAR-08)', () => {
    const svg = mapSvg({ bands, colors: {}, edges: [], nodes: [node('hidden:1', 0, 0, { hidden: true, reference: '', title: 'CI d\'un autre périmètre', status: 'Hors service', criticality: null })] })
    expect(svg).toContain('CI d&#39;un autre périmètre')
    expect(svg).not.toContain('Hors service')
  })

  it('fait passer une arête longue à droite de la colonne', () => {
    expect(edgePath({ x: 0, y: 300 }, { x: 0, y: 0 }, 's-right', 't-right', 18).d).toBe('M216,334 H234 V34 H216')
  })
})
