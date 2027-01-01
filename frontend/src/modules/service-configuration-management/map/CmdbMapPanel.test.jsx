import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import CmdbMapPanel from './CmdbMapPanel'
import { api } from '../../../api'

vi.mock('../../../api', () => ({ api: { configurationItems: { critical: vi.fn() } } }))

// La carte React Flow ne se dessine pas dans jsdom : elle est remplacée par une liste cliquable de ses nœuds.
let lastFlowProps
vi.mock('./CmdbFlow', () => ({
  default: props => {
    lastFlowProps = props
    return (
      <ul aria-label="Carte de la CMDB">
        {props.map.nodes.map(n => (
          <li key={n.key} data-found={n.key === props.found ? 'oui' : 'non'} onClick={() => props.onSelect?.(n)}>
            {n.hidden ? n.title : n.reference}
          </li>
        ))}
      </ul>
    )
  },
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })

const map = {
  nodes: [
    { key: 'service:3', kind: 'service', id: 3, tier: 2, reference: 'SVC-2026-0003', title: 'Gestion des sinistres', status: 'En service', hidden: false, distance: 0 },
    { key: 'ci:7', kind: 'ci', id: 7, tier: 1, reference: 'CI-2026-0007', title: 'Portail sinistre', ciType: 'Application', status: 'En service', hidden: false, distance: 1 },
    { key: 'hidden:1', kind: 'ci', id: 0, tier: 0, reference: '', title: 'CI d\'un autre périmètre', ciType: 'Serveur', status: 'En service', hidden: true, distance: 2 },
  ],
  edges: [
    { source: 'ci:7', target: 'service:3', relation: 'Supporte' },
    { source: 'hidden:1', target: 'ci:7', relation: 'Héberge' },
  ],
  truncated: true, omitted: 4, tooMany: false, count: 3,
}
const show = (m = map) => render(<MemoryRouter><CmdbMapPanel reloadKey={1} csvName="carte.csv" load={() => Promise.resolve(m)} /></MemoryRouter>)

it('CAR-05, CAR-10 : dessine la carte, dit qu’elle est tronquée, et trouve un élément', async () => {
  show()
  const carte = await screen.findByRole('list', { name: 'Carte de la CMDB' })
  expect(within(carte).getAllByRole('listitem')).toHaveLength(3)
  expect(screen.getByText(/Carte tronquée aux 500 éléments les plus proches : 4/)).toBeTruthy()
  expect(screen.getByText('Tier 2 : 1 · Tier 1 : 1 · Tier 0 : 1')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Chercher un élément de la carte'), { target: { value: 'portail' } })
  fireEvent.click(screen.getByRole('button', { name: 'Chercher' }))
  expect(within(carte).getByText('CI-2026-0007').getAttribute('data-found')).toBe('oui')
})

it('CAR-08, CAR-11 : la vue en tableau ne décrit pas un CI d’un autre périmètre', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Tableau' }))
  const table = screen.getByRole('table', { name: 'Carte en tableau' })
  const rows = within(table).getAllByRole('row').slice(1).map(r => r.textContent)
  expect(rows[0]).toContain('Tier 1 — Applications et données')
  expect(rows[0]).toContain('Supporte')
  expect(rows[1]).toContain('CI d\'un autre périmètre')
  expect(within(table).queryByRole('link', { name: /autre périmètre/ })).toBeNull()
  // Tableau commun : en-têtes de colonne, et dans la carte d'un téléphone le tier en tête, l'élément en titre.
  expect(within(table).getAllByRole('columnheader').map(h => [h.textContent, h.getAttribute('scope')])).toEqual(
    [['Tier', 'col'], ['Élément', 'col'], ['Relation', 'col'], ['Élément relié', 'col'], ['Distance', 'col']])
  const first = within(table).getAllByRole('row')[1]
  expect([...first.children].map(c => c.dataset.cell ?? c.dataset.label)).toEqual(['status', 'title', 'Relation', 'Élément relié', 'Distance'])
})

it('CAR-07 : au-delà de 500 éléments, demande un filtre au lieu de dessiner', async () => {
  show({ nodes: [], edges: [], truncated: false, omitted: 0, tooMany: true, count: 812 })
  expect(await screen.findByText(/La carte compte 812 éléments/)).toBeTruthy()
  expect(screen.queryByRole('list', { name: 'Carte de la CMDB' })).toBeNull()
})

it('CAR-12 : simule la panne d’un élément sans rien modifier, et dit ce qu’elle touche', async () => {
  show()
  fireEvent.change(await screen.findByLabelText('Simuler la panne d’un élément'), { target: { value: 'ci:7' } })
  const notice = screen.getByText(/Si/, { selector: 'div.notice' })
  expect(notice.textContent).toContain('Si CI-2026-0007 Portail sinistre tombe : 1 élément touché, dont le service Gestion des sinistres.')
  expect(notice.textContent).toContain('rien n’est modifié ni notifié')
  fireEvent.click(screen.getByRole('button', { name: 'Arrêter la simulation' }))
  expect(screen.queryByText(/Simulation seulement/)).toBeNull()
})

it('CAR-13 : affiche les écarts de continuité du service', async () => {
  show({ ...map, truncated: false, coherence: [{ kind: 'rto', key: 'ci:7', message: 'CI-2026-0007 Portail sinistre : RTO de 8 h, au-delà du RTO cible du service (4 h).' }] })
  expect(await screen.findByText('Continuité du service : 1 écart')).toBeTruthy()
  expect(screen.getByText(/RTO de 8 h, au-delà du RTO cible/)).toBeTruthy()
})

// Audit de design, A41 : sur téléphone la carte est illisible ; la vue en tableau s'ouvre d'abord.
it('A41 : à 640 px et moins, la vue en tableau s’ouvre par défaut, la carte reste à un clic', async () => {
  const before = window.matchMedia
  window.matchMedia = q => ({ matches: q === '(max-width: 640px)', media: q, addEventListener() {}, removeEventListener() {}, addListener() {}, removeListener() {} })
  try {
    show()
    expect(await screen.findByRole('table', { name: 'Carte en tableau' })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Tableau' }).getAttribute('aria-pressed')).toBe('true')
    expect(screen.queryByRole('list', { name: 'Carte de la CMDB' })).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Carte' }))
    expect(await screen.findByRole('list', { name: 'Carte de la CMDB' })).toBeTruthy()
  } finally { window.matchMedia = before }
})

it('ouvre le tiroir d’inspection au clic simple, isole la chaîne (projecteur) et calcule un chemin A→B', async () => {
  const rich = {
    nodes: [
      { key: 'service:1', kind: 'service', id: 1, tier: 2, reference: 'SVC-1', title: 'Portail', status: 'En service', criticality: 'Critique', hidden: false, distance: 0 },
      { key: 'ci:1', kind: 'ci', id: 1, tier: 1, reference: 'APP-1', title: 'API', ciType: 'Application', status: 'En service', criticality: 'Critique', hidden: false, distance: 1 },
      { key: 'ci:2', kind: 'ci', id: 2, tier: 0, reference: 'VM-1', title: 'vm-api', ciType: 'Serveur', status: 'En service', criticality: 'Critique', hidden: false, distance: 2 },
      { key: 'ci:9', kind: 'ci', id: 9, tier: 0, reference: 'ISO-1', title: 'Sonde isolée', ciType: 'Serveur', status: 'En service', criticality: 'Moyenne', hidden: false, distance: 0 },
    ],
    edges: [
      { source: 'ci:1', target: 'service:1', relation: 'Supporte' },
      { source: 'ci:2', target: 'ci:1', relation: 'Héberge' },
    ],
    truncated: false, omitted: 0, tooMany: false, count: 4,
  }
  show(rich)
  const carte = await screen.findByRole('list', { name: 'Carte de la CMDB' })

  // Clic simple -> tiroir latéral d'inspection + projecteur.
  fireEvent.click(within(carte).getByText('APP-1'))
  const inspector = screen.getByRole('complementary', { name: 'Détails de l’élément sélectionné' })
  expect(within(inspector).getByText(/APP-1 · API/)).toBeTruthy()
  fireEvent.click(within(inspector).getByRole('button', { name: 'Isoler la chaîne' }))
  expect(screen.getByText(/Mode Projecteur/)).toBeTruthy()
  expect(lastFlowProps.spotlight.nodes.size).toBe(3)

  // Masquer les isolés cache ISO-1.
  fireEvent.click(screen.getByLabelText(/Masquer les isolés \(1\)/))
  expect(within(carte).queryByText('ISO-1')).toBeNull()

  // Orientation horizontale.
  fireEvent.click(screen.getByRole('button', { name: /Orientation : Verticale/ }))
  expect(lastFlowProps.orientation).toBe('horizontal')

  // Chemin A -> B : VM-1 vers SVC-1 (2 sauts).
  fireEvent.click(screen.getByRole('button', { name: 'Chemin A → B' }))
  fireEvent.click(within(carte).getByText('VM-1'))
  fireEvent.click(within(carte).getByText('SVC-1'))
  expect(screen.getByText(/2 sauts \(3 éléments\)/)).toBeTruthy()
  expect(lastFlowProps.shortest.found).toBe(true)
})

const chain = {
  nodes: [
    { key: 'service:1', kind: 'service', id: 1, tier: 2, reference: 'SVC-1', title: 'Messagerie', status: 'En service', criticality: 'Élevée', hidden: false, distance: 0 },
    { key: 'ci:1', kind: 'ci', id: 1, tier: 1, reference: 'APP-1', title: 'Courrier', ciType: 'Application', status: 'En service', hidden: false, distance: 1 },
    { key: 'ci:2', kind: 'ci', id: 2, tier: 1, reference: 'DAT-1', title: 'Boîtes', ciType: 'Données', status: 'En service', hidden: false, distance: 2 },
    { key: 'ci:3', kind: 'ci', id: 3, tier: 0, reference: 'SRV-1', title: 'Hôte', ciType: 'Serveur', status: 'En service', hidden: false, distance: 2 },
  ],
  edges: [
    { source: 'ci:1', target: 'service:1', relation: 'Supporte' }, { source: 'ci:1', target: 'ci:2', relation: 'Lit' },
    { source: 'ci:3', target: 'ci:1', relation: 'Héberge' },
  ],
  truncated: false, omitted: 0, tooMany: false, count: 4,
}
const simulation = () => screen.getByText(/Simulation seulement/, { selector: 'div.notice' }).textContent

it('CAR-12 : l’affichage choisi ne change pas le résultat d’une simulation', async () => {
  show(chain)
  fireEvent.change(await screen.findByLabelText('Simuler la panne d’un élément'), { target: { value: 'ci:3' } })
  expect(simulation()).toContain('Si SRV-1 Hôte tombe : 2 éléments touchés, dont le service Messagerie.')
  // Le tier de l'application replié : la panne va toujours jusqu'au service.
  act(() => lastFlowProps.onToggleTier(1))
  expect(lastFlowProps.map.nodes.map(n => n.key)).not.toContain('ci:1')
  expect(simulation()).toContain('2 éléments touchés, dont le service Messagerie. 1 n’est pas dessiné avec l’affichage choisi.')
  // Le tier de l'élément en panne replié : il garde son nom.
  act(() => lastFlowProps.onToggleTier(0))
  expect(simulation()).toContain('Si SRV-1 Hôte tombe : 2 éléments touchés')
  act(() => { lastFlowProps.onToggleTier(0); lastFlowProps.onToggleTier(1) })
  // Les relations de données masquées : la perte des données touche toujours l'application et le service.
  fireEvent.change(screen.getByLabelText('Simuler la panne d’un élément'), { target: { value: 'ci:2' } })
  fireEvent.change(screen.getByLabelText('Filtrer par famille de relations'), { target: { value: 'structure' } })
  expect(simulation()).toContain('Si DAT-1 Boîtes tombe : 2 éléments touchés, dont le service Messagerie.')
  // L'arête dessinée à un autre rang reste désignée par celui de la carte entière.
  expect(lastFlowProps.map.edges.filter(e => lastFlowProps.touched.edges.has(e.index)).map(e => e.relation)).toEqual(['Supporte'])
})

it('CAR-11 : la recherche et le tableau portent sur la carte entière ; un résultat replié est redessiné', async () => {
  show(chain)
  await screen.findByRole('list', { name: 'Carte de la CMDB' })
  act(() => lastFlowProps.onToggleTier(0))
  expect(lastFlowProps.map.nodes.map(n => n.key)).not.toContain('ci:3')
  fireEvent.change(screen.getByLabelText('Chercher un élément de la carte'), { target: { value: 'hôte' } })
  fireEvent.click(screen.getByRole('button', { name: 'Chercher' }))
  expect(lastFlowProps.map.nodes.map(n => n.key)).toContain('ci:3')
  expect(lastFlowProps.found).toBe('ci:3')
  act(() => lastFlowProps.onToggleTier(0))
  fireEvent.change(screen.getByLabelText('Chercher un élément de la carte'), { target: { value: '' } })
  fireEvent.click(screen.getByRole('button', { name: 'Tableau' }))
  expect(within(screen.getByRole('table', { name: 'Carte en tableau' })).getAllByText('SRV-1')).toHaveLength(1)
})

it('CAR-10 : chercher un élément porté par deux hôtes le redessine, quel que soit l’hôte replié', async () => {
  const ci = (key, title) => ({ key, kind: 'ci', id: 1, tier: 0, reference: key, title, ciType: 'Serveur', status: 'En service', hidden: false, distance: 0 })
  const feuilles = [1, 2, 3, 4].map(i => ci(`f${i}`, `vm-${i}`))
  show({
    nodes: [ci('h1', 'premier'), ci('h2', 'second'), ...feuilles],
    edges: ['h1', 'h2'].flatMap(h => feuilles.map(f => ({ source: h, target: f.key, relation: 'Héberge' }))),
    truncated: false, omitted: 0, tooMany: false, count: 6,
  })
  await screen.findByRole('list', { name: 'Carte de la CMDB' })
  for (const hote of ['h1', 'h2']) {
    act(() => lastFlowProps.onToggleCluster(hote))
    expect(lastFlowProps.map.nodes.map(n => n.key)).not.toContain('f2')
    fireEvent.change(screen.getByLabelText('Chercher un élément de la carte'), { target: { value: 'vm-2' } })
    fireEvent.click(screen.getByRole('button', { name: 'Chercher' }))
    expect(lastFlowProps.map.nodes.map(n => n.key)).toContain('f2')
  }
})

it('CAR-14 : les composants critiques viennent de l’API, à la demande, avec ce que leur perte touche', async () => {
  api.configurationItems.critical.mockResolvedValue([{ id: 3, touches: ['SVC-1 Messagerie'] }, { id: 99, touches: ['SVC-9 Ailleurs'] }])
  show(chain)
  const button = await screen.findByRole('button', { name: 'Composants critiques' })
  expect(api.configurationItems.critical).not.toHaveBeenCalled()
  fireEvent.click(button)
  // Seuls ceux de la carte comptent.
  expect(await screen.findByRole('button', { name: 'Composants critiques (1)' })).toBeTruthy()
  expect(lastFlowProps.showCritical).toBe(true)
  fireEvent.click(screen.getByText('SRV-1', { selector: 'li' }))
  expect(screen.getByText('Sa perte touche : SVC-1 Messagerie.')).toBeTruthy()
})

it('dit que la liste des composants critiques n’a pas pu être lue', async () => {
  api.configurationItems.critical.mockRejectedValue(new Error('Service indisponible'))
  show(chain)
  fireEvent.click(await screen.findByRole('button', { name: 'Composants critiques' }))
  expect(await screen.findByText('Service indisponible')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Composants critiques' }).getAttribute('aria-pressed')).toBe('false')
  // Un nouvel essai qui aboutit efface l'erreur.
  api.configurationItems.critical.mockResolvedValue([{ id: 3, touches: ['SVC-1 Messagerie'] }])
  fireEvent.click(screen.getByRole('button', { name: 'Composants critiques' }))
  expect(await screen.findByRole('button', { name: 'Composants critiques (1)' })).toBeTruthy()
  expect(screen.queryByText('Service indisponible')).toBeNull()
})
