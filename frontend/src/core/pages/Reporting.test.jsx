import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Reporting, { periodBounds } from './Reporting'
import { toCsv } from './reporting/exportCsv'
import { resetFeatures } from '../features'

const overview = {
  period: { from: '2026-09-13', to: '2026-10-12' },
  health: { score: 75, level: 'Dégradé', factors: [
    { label: 'Incidents majeurs ouverts', count: 1, penalty: 25, rule: '−25 chacun, 50 au plus' }] },
  kpis: { majorIncidentsOpen: 1, slaRate: 92.5, slaMeasured: 40, changesThisWeek: 3, projectsAtRisk: 0 },
  projectsAtRisk: [],
  volume: [{ date: '2026-10-11T00:00:00Z', incidents: 2, requests: 1, changes: 0 },
           { date: '2026-10-12T00:00:00Z', incidents: 4, requests: 3, changes: 1 }],
  priorityMatrix: [{ level: 'Critique', incidents: 1, problems: 0 }, { level: 'Élevée', incidents: 2, problems: 1 },
                   { level: 'Moyenne', incidents: 0, problems: 0 }, { level: 'Basse', incidents: 0, problems: 0 }],
  badges: { incidents: { count: 3, tone: 'bad' }, problems: { count: 0, tone: 'wait' },
            changesProjects: { count: 0, tone: 'wait' }, compliance: { count: 1, tone: 'wait' } }
}
const incidents = {
  kpis: { mttrHours: 5.5, mttdHours: null, mttdMeasured: 0, fcr: 50, resolved: 2, open: 1 },
  backlog: [{ bucket: '< 24 h', count: 1 }, { bucket: '1 à 7 j', count: 0 }, { bucket: '> 7 j', count: 0 }],
  burnUp: [{ date: '2026-10-12T00:00:00Z', created: 3, resolved: 2 }],
  byCategory: [], byService: [],
  watch: [{ id: 9, reference: 'INC-2026-0009', title: 'Paie arrêtée', priority: 'P1', isMajor: true, status: 'Nouveau',
            ownerDisplayName: 'Hery', resolutionDueAt: null, sla: 'Sans SLA', affectedService: 'Paie' },
          { id: 10, reference: 'INC-2026-0010', title: 'Messagerie lente', priority: 'P3', isMajor: false, status: 'En cours',
            ownerDisplayName: 'Hery', resolutionDueAt: '2026-10-12T10:00:00Z', sla: 'SLA dépassé', affectedService: 'Messagerie' }]
}

const assisted = {
  triage: { fields: [{ field: 'category', label: 'Catégorie', decided: 4, acceptedShare: 50, correctedShare: 25, rejectedShare: 25, leftShare: 0, pending: 1 },
    { field: 'impact', label: 'Impact', decided: 0, acceptedShare: 0, correctedShare: 0, rejectedShare: 0, leftShare: 0, pending: 0 }] },
  cmdb: null,
}
const answer = (tab) => Promise.resolve(tab === 'overview' ? overview : tab === 'assisted' ? assisted : incidents)
const dashboard = vi.fn(answer)
let role = 'User'
let enabled = []
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', role }),
  api: {
    features: () => Promise.resolve(enabled),
    services: { list: () => Promise.resolve([{ title: 'Paie' }, { title: 'Messagerie' }]) },
    reports: { dashboard: (...a) => dashboard(...a) }
  }
}))
vi.mock('../usePerimeters', () => ({ default: () => [], perimeterName: () => '' }))

afterEach(() => { cleanup(); dashboard.mockClear(); dashboard.mockImplementation(answer); role = 'User'; enabled = []; resetFeatures() })

const renderAt = (url) => render(<MemoryRouter initialEntries={[url]}><Reporting /></MemoryRouter>)

it('ouvre sur la synthèse : score de santé, alerte des incidents majeurs, badges des onglets', async () => {
  renderAt('/reports')
  expect(await screen.findByText('75')).toBeTruthy()
  expect(screen.getByText('Alerte : à traiter en priorité')).toBeTruthy()
  // Libellé court à l'écran, nom complet pour les lecteurs d'écran (les deux dans le texte).
  const tabs = screen.getAllByRole('tab').map(t => t.textContent)
  expect(tabs).toEqual(['SynthèseSynthèse globale', 'Incidents 3', 'Demandes', 'Problèmes', 'Changements & projets',
    'ConformitéConformité & métriques 1', 'ConfigurationConfiguration & inventaire'])
  expect(screen.getByRole('tab', { name: /^Conformité & métriques/ })).toBeTruthy()
  expect(screen.getByRole('tab', { name: 'Synthèse globale' }).querySelector('[aria-hidden]').textContent).toBe('Synthèse')
  expect(screen.getByLabelText('3 alerte(s)').className).toContain('bad')
})

it('le nom lu d\'un onglet à pastille sépare le libellé du compte, libellé court compris', async () => {
  renderAt('/reports')
  await screen.findByText('75')
  expect(screen.getByRole('tab', { name: 'Incidents 3 alerte(s)' })).toBeTruthy()
  expect(screen.getByRole('tab', { name: 'Conformité & métriques 1 alerte(s)' })).toBeTruthy()
})

it('passe la période et le service à l\'API, et filtre les incidents à suivre', async () => {
  renderAt('/reports?tab=incidents&period=7&service=Paie')
  expect(await screen.findByText('Paie arrêtée')).toBeTruthy()
  const [tab, params] = dashboard.mock.calls.find(c => c[0] === 'incidents')
  expect(tab).toBe('incidents')
  expect(params.service).toBe('Paie')
  expect((new Date(params.to) - new Date(params.from)) / 86400000).toBe(6)

  fireEvent.change(screen.getByLabelText('Filtrer les incidents à suivre'), { target: { value: 'SLA dépassé' } })
  const table = screen.getByRole('table')
  expect(within(table).queryByText('Paie arrêtée')).toBeNull()
  expect(within(table).getByText('Messagerie lente')).toBeTruthy()
})

it('change d\'onglet sans passer à la vue les données de l\'onglet précédent', async () => {
  dashboard.mockImplementation((tab) => Promise.resolve(tab === 'overview' ? overview : tab === 'incidents' ? incidents
    : { kpis: { open: 4, knownErrors: 1, incidentsPerProblem: 2, rcaPending: 0 }, topServices: [],
        funnel: [{ stage: 'Identifié', count: 4 }], actions: { open: 0, overdue: 0, done: 0, overdueList: [] } }))
  renderAt('/reports?tab=incidents')
  expect(await screen.findByText('Paie arrêtée')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Problèmes' }))
  expect(await screen.findByText('Entonnoir de résolution')).toBeTruthy()
})

it('période personnalisée : bornes conservées ; sinon, N jours jusqu\'à aujourd\'hui inclus', () => {
  expect(periodBounds('custom', '2026-01-01', '2026-03-31')).toEqual({ from: '2026-01-01', to: '2026-03-31' })
  expect(periodBounds('30', null, null, new Date(2026, 9, 12))).toEqual({ from: '2026-09-13', to: '2026-10-12' })
})

it('CSV pour Excel : séparateur « ; », décimales à la française, champs protégés', () => {
  const csv = toCsv([{ title: 'Indicateurs', header: ['Indicateur', 'Valeur'], rows: [['MTTR; heures', 5.5], ['Vide', null]] }])
  expect(csv).toBe('Indicateurs\r\nIndicateur;Valeur\r\n"MTTR; heures";5,5\r\nVide;')
})

it('REP-70, constat 10 : les gestionnaires lisent la qualité des fonctionnalités assistées activées', async () => {
  role = 'Manager'
  enabled = ['assisted-ticket-triage']
  renderAt('/reports?tab=assisted')
  const row = (await screen.findByText('Catégorie')).closest('tr')
  const panel = screen.getByRole('tabpanel', { name: 'Fonctionnalités assistées' })
  expect(dashboard).toHaveBeenCalledWith('assisted', expect.objectContaining({ from: expect.any(String) }))
  expect([...row.querySelectorAll('td')].map(c => c.textContent)).toEqual(['Catégorie', '4', '50 %', '25 %', '25 %', '0 %', '1'])
  // Rien de décidé : pas de part qui ressemble à une valeur.
  expect([...within(panel).getByText('Impact').closest('tr').querySelectorAll('td')].map(c => c.textContent).slice(2, 6)).toEqual(['—', '—', '—', '—'])
  // La CMDB assistée coupée n'a pas sa partie.
  expect(within(panel).queryByText('CMDB assistée')).toBeNull()
})

it('REP-70, RED-11 : la rédaction assistée seule ouvre l’onglet, avec les décisions de ses brouillons par tâche', async () => {
  role = 'Manager'
  enabled = ['assisted-drafting']
  dashboard.mockImplementation(tab => (tab === 'assisted'
    ? Promise.resolve({ triage: null, cmdb: null, drafting: { tasks: [
      { task: 'article', label: 'Article', decided: 4, acceptedShare: 25, correctedShare: 50, rejectedShare: 25, expiredShare: 0, pending: 1 },
      { task: 'review', label: 'Revue d’incident majeur', decided: 0, acceptedShare: 0, correctedShare: 0, rejectedShare: 0, expiredShare: 0, pending: 0 },
    ] } })
    : answer(tab)))
  renderAt('/reports?tab=assisted')
  const row = (await screen.findByText('Article')).closest('tr')
  expect([...row.querySelectorAll('td')].map(c => c.textContent)).toEqual(['Article', '4', '25 %', '50 %', '25 %', '0 %', '1'])
  expect(screen.getByRole('heading', { name: 'Rédaction assistée' })).toBeTruthy()
  dashboard.mockImplementation(answer)
})

it('REP-70 : ni l’agent, ni une installation sans fonctionnalité assistée ne voient l’onglet', async () => {
  enabled = ['assisted-ticket-triage']
  renderAt('/reports')
  await screen.findByText('75')
  expect(screen.queryByRole('tab', { name: 'Fonctionnalités assistées' })).toBeNull()
  cleanup(); resetFeatures()
  role = 'Manager'; enabled = []
  renderAt('/reports')
  await screen.findByText('75')
  expect(screen.queryByRole('tab', { name: 'Fonctionnalités assistées' })).toBeNull()
})

it('constats 7 à 9 : indicateurs de l’instant signalés, carte des priorités nommée, périmètre à l’impression', async () => {
  renderAt('/reports')
  expect(await screen.findByText('75')).toBeTruthy()
  const kpi = label => screen.getByText(label).closest('.kpi')
  expect(kpi('Incidents majeurs en cours').textContent).toContain('À l’instant, hors période')
  expect(kpi('Changements planifiés cette semaine').textContent).toContain('Semaine en cours, hors période')
  // La période règle la résolution dans le SLA : pas de mention.
  expect(kpi('Résolution dans le SLA').textContent).not.toContain('hors période')
  expect(screen.getByRole('heading', { name: 'Incidents et problèmes ouverts par priorité' })).toBeTruthy()
  expect(screen.queryByText(/Matrice d'impact/)).toBeNull()
  expect(document.querySelector('.report-print-head').textContent).toContain('périmètre : tous mes périmètres')
})

