import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ReconstructionCapacity, { PERIOD_MS } from './ReconstructionCapacity'

const LEVELS = ['Non cartographié', 'Cartographié', 'Cadré', 'Préparé', 'Testé', 'Éprouvé']
const service = (id, title, criticality, level, missing, nextLevelGain, rtoHours = null) => ({
  id, reference: `SVC-2026-000${id}`, title, criticality, level, levelName: LEVELS[level], missing: [missing], nextLevelGain,
  rtoHours, rpoHours: null, estimatedHours: null, perimeterId: 3 })
// Trois services : Paie (Élevée, niveau 1), Messagerie (Moyenne, niveau 2), Archives (Faible, niveau 0) → indice 23.
const capacity = (extra = {}) => ({
  index: 23, weightedLevel: 1.2, highIndex: 20, formula: '100 × Σ (poids × niveau) / (5 × Σ poids)', target: null,
  byLevel: LEVELS.map((name, level) => ({ level, name, count: [1, 1, 1, 0, 0, 0][level] })),
  byCriticality: [
    { criticality: 'Élevée', counts: [0, 1, 0, 0, 0, 0] }, { criticality: 'Moyenne', counts: [0, 0, 1, 0, 0, 0] },
    { criticality: 'Faible', counts: [1, 0, 0, 0, 0, 0] }],
  services: [
    service(1, 'Paie', 'Élevée', 1, 'RTO et RPO cibles du service à fixer.', 10),
    service(2, 'Messagerie', 'Moyenne', 2, 'Sans durée de reconstruction : CI-2026-0007 srv-mail.', 6.7, 8),
    service(3, 'Archives', 'Faible', 0, 'Aucun CI sur la carte du service.', 3.3)],
  ...extra,
})
const target = { index: 60, dueOn: '2027-03-01T00:00:00Z', gap: -37, reached: false, overdue: false, updatedBy: 'Hery Rakoto', updatedAt: '2026-12-21T09:00:00Z' }

const continuity = {
  capacity: vi.fn(), capacityCsv: vi.fn(() => Promise.resolve()), simulate: vi.fn(), setTarget: vi.fn(() => Promise.resolve(target)),
  removeTarget: vi.fn(() => Promise.resolve(null)),
  history: vi.fn(() => Promise.resolve({ weeks: [], comparison: null, target: null, services: [] })),
}
let user = { role: 'Admin' }
let perimeters = []
vi.mock('../../../api', () => ({ api: { continuity: new Proxy({}, { get: (_, k) => (...a) => continuity[k](...a) }) }, getUser: () => user }))
vi.mock('../../../core/usePerimeters', () => ({
  default: () => perimeters, perimeterName: (list, id) => list.find(p => p.id === id)?.name ?? '',
}))

beforeEach(() => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity()))
  continuity.simulate.mockImplementation(() => Promise.resolve({ index: 23, simulatedIndex: 37, gain: 14, target: null }))
})
afterEach(() => {
  cleanup(); vi.useRealTimers(); Object.values(continuity).forEach(f => f.mockClear()); user = { role: 'Admin' }; perimeters = []
  Object.defineProperty(document, 'hidden', { configurable: true, value: false })
})

/** La phrase d'un signal, sa tuile ouverte ; fermée, elle n'est pas à l'écran. */
const signal = async title => {
  const button = await screen.findByRole('button', { name: new RegExp('^' + title) })
  const panel = document.getElementById(button.getAttribute('aria-controls'))
  expect(panel.hidden).toBe(true)
  fireEvent.click(button)
  expect(button.getAttribute('aria-expanded')).toBe('true')
  expect(panel.hidden).toBe(false)
  return panel.querySelector('p')
}
const renderAt = (url = '/continuity/capacity') => render(<MemoryRouter initialEntries={[url]}><ReconstructionCapacity /></MemoryRouter>)
const tile = label => screen.getByText(label).closest('.kpi, .capacity-posture')
const rows = () => within(screen.getByRole('table', { name: 'Priorités' })).getAllByRole('row').slice(1)

it('montre l\'indice, sa formule, la répartition par niveau et les priorités avec ce qui manque', async () => {
  renderAt()
  expect(await screen.findByText('Indice de capacité de reconstruction')).toBeTruthy()
  expect(continuity.capacity).toHaveBeenCalledWith('')
  expect(within(tile('Indice de capacité de reconstruction')).getByText('23')).toBeTruthy()
  expect(within(tile('Niveau moyen pondéré')).getByText('3 services En service')).toBeTruthy()
  expect(within(tile('Niveau moyen pondéré')).getByText('1,2')).toBeTruthy()
  expect(within(tile('Indice des services de criticité Élevée')).getByText('20')).toBeTruthy()
  // Le tableau par criticité et par niveau tient dans sa carte : ses colonnes sont titrées en court.
  const byCriticality = screen.getByRole('table', { name: 'Nombre de services par criticité et par niveau de préparation' })
  expect(within(byCriticality).getAllByRole('columnheader').map(h => h.textContent)).toEqual(['Criticité', ...LEVELS.map((name, level) => `Niv. ${level}${name}`)])
  // L'ensemble n'a pas d'objectif : il se fixe par périmètre, et aucun formulaire ne s'offre.
  expect(within(tile('Objectif')).getByText('Se fixe par périmètre')).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Fixer l’objectif' })).toBeNull()
  expect(screen.getByText(/Indice = 100 × Σ \(poids × niveau\)/)).toBeTruthy()

  const byLevel = screen.getByRole('region', { name: 'Services par niveau' })
  expect(within(byLevel).getAllByRole('button').map(r => r.textContent).slice(0, 3)).toEqual(['0 · Non cartographié1', '1 · Cartographié1', '2 · Cadré1'])
  // Les priorités gardent l'ordre de l'API ; chaque service porte son niveau, ce qui lui manque et son gain.
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0001 Paie', 'SVC-2026-0002 Messagerie', 'SVC-2026-0003 Archives'])
  expect(rows()[1].textContent).toContain('2 · Cadré')
  expect(rows()[1].textContent).toContain('Sans durée de reconstruction : CI-2026-0007 srv-mail.')
  expect(rows()[1].textContent).toContain('+6,7')
  expect(rows()[0].querySelector('a').getAttribute('href')).toBe('/services/1')
})

it('montre les opérations en cours, leur avancement et leur reprise projetée, chacune vers sa fiche', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ operations: [
    { id: 7, reference: 'EXE-2026-0007', title: 'Perte du site', format: 'Simulation', real: false, startedAt: '2026-12-28T08:00:00Z',
      done: 1, total: 4, aimed: 2, recovered: 1, atRisk: 1, projectedAt: '2026-12-28T12:00:00Z', incomplete: true },
    { id: 9, reference: 'EXE-2026-0009', title: 'Panne du stockage', format: 'Activation réelle', real: true, startedAt: '2026-12-28T09:00:00Z',
      done: 3, total: 3, aimed: 1, recovered: 1, atRisk: 0, projectedAt: null, incomplete: false },
  ] })))
  renderAt()
  const section = await screen.findByRole('region', { name: 'Opérations en cours' })
  const [first, second] = within(section).getAllByRole('listitem')
  expect(first.querySelector('a').getAttribute('href')).toBe('/continuity/exercises/7')
  expect(first.textContent).toContain('1 / 4 étapes faites · 1 / 2 services repris · 1 en risque ou dépassé(s)')
  // Une étape restante sans durée : la reprise projetée est un minimum.
  expect(first.textContent).toContain('Reprise projetée : au plus tôt')
  expect(within(second).getByText('Activation réelle')).toBeTruthy()
  expect(second.textContent).not.toContain('Reprise projetée')
  // Réduit, le bandeau garde son compte ; on le rouvre.
  fireEvent.click(within(section).getByRole('button', { name: 'Réduire' }))
  expect(within(section).queryAllByRole('listitem')).toEqual([])
  expect(within(section).getByText('2 opérations en cours')).toBeTruthy()
  fireEvent.click(within(section).getByRole('button', { name: 'Afficher' }))
  expect(within(section).getAllByRole('listitem')).toHaveLength(2)
})

it('montre les preuves du champ, et chaque service dont la preuve est à confirmer vers sa fiche', async () => {
  const proven = { ...service(4, 'Annuaire', 'Élevée', 5, '', null, 4), missing: [], proofToConfirm: true }
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({
    proofs: { expected: 2, proven: 1, withinRto: 1, toConfirm: 1 }, services: [...capacity().services, proven] })))
  renderAt()
  const line = await signal('Preuves \\(12 mois\\)')
  expect(line.textContent).toContain('1 service(s) éprouvé(s) depuis 12 mois sur 2 doté(s) d’un RTO cible, dont 1 dans le RTO cible')
  expect(line.textContent).toContain('1 preuve à confirmer : SVC-2026-0004 Annuaire')
  expect(within(line).getByRole('link').getAttribute('href')).toBe('/services/4')
})

it('sans épreuve ni preuve à confirmer, les preuves le disent', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ proofs: { expected: 1, proven: 0, withinRto: 0, toConfirm: 0 } })))
  renderAt()
  const line = await signal('Preuves \\(12 mois\\)')
  expect(line.textContent).toBe('Preuves : 0 service(s) éprouvé(s) depuis 12 mois sur 1 doté(s) d’un RTO cible ; aucune preuve à confirmer.')
})

it('montre les périmètres exercés en crise, et chacun des autres vers son programme annuel', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ crises: { perimeters: 3, exercised: 1, missing: [
    { id: 4, name: 'Siège', lastCrisisOn: '2025-06-12T00:00:00Z' }, { id: 5, name: 'Usine', lastCrisisOn: null }] } })))
  renderAt()
  const line = await signal('Exercices de crise')
  expect(line.textContent).toBe('Crise : 1 périmètre(s) exercé(s) en crise depuis 12 mois sur 3 ; sans Crise réalisée depuis 12 mois : Siège (dernière le 12/06/2025), Usine (jamais).')
  expect(within(line).getAllByRole('link').map(a => a.getAttribute('href'))).toEqual(['/continuity/programme?perimeter=4', '/continuity/programme?perimeter=5'])
})

it('tous les périmètres exercés en crise, la ligne n\'en nomme aucun', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ crises: { perimeters: 2, exercised: 2, missing: [] } })))
  renderAt()
  const line = await signal('Exercices de crise')
  expect(line.textContent).toBe('Crise : 2 périmètre(s) exercé(s) en crise depuis 12 mois sur 2.')
})

it('montre les constats sans suite et les suites en retard, chacun vers sa fiche', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ findings: {
    open: 3, exercises: [{ id: 7, reference: 'EXE-2026-0007', title: 'Crise annuaire', open: 2 }, { id: 9, reference: 'EXE-2026-0009', title: 'Reprise paie', open: 1 }],
    late: 1, improvements: [{ id: 12, reference: 'AMI-2026-0012', title: 'Désigner la cellule de crise', dueDate: '2026-12-20T00:00:00Z' }] } })))
  renderAt()
  const line = await signal('Constats')
  expect(line.textContent).toBe('Constats : 3 constat(s) sans suite : EXE-2026-0007 Crise annuaire (2), EXE-2026-0009 Reprise paie (1) ; 1 suite(s) en retard : AMI-2026-0012 Désigner la cellule de crise (échéance le 20/12/2026).')
  expect(within(line).getAllByRole('link').map(a => a.getAttribute('href'))).toEqual(['/continuity/exercises/7', '/continuity/exercises/9', '/improvements/12'])
})

it('une suite en retard d\'un périmètre qu\'on ne voit pas est comptée, sans lien ni échéance', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ findings: {
    open: 0, exercises: [], late: 2, improvements: [
      { id: 12, reference: 'AMI-2026-0012', title: 'Désigner la cellule de crise', dueDate: '2026-12-20T00:00:00Z', hidden: false },
      { id: 0, reference: '', title: 'Amélioration d\'un autre périmètre', dueDate: null, hidden: true }] } })))
  renderAt()
  const line = await signal('Constats')
  expect(line.textContent).toBe('Constats : aucun constat sans suite ; 2 suite(s) en retard : AMI-2026-0012 Désigner la cellule de crise (échéance le 20/12/2026), Amélioration d\'un autre périmètre.')
  expect(within(line).getAllByRole('link').map(a => a.getAttribute('href'))).toEqual(['/improvements/12'])
})

it('sans constat ouvert ni suite en retard, la ligne le dit', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ findings: { open: 0, exercises: [], late: 0, improvements: [] } })))
  renderAt()
  const line = await signal('Constats')
  expect(line.textContent).toBe('Constats : aucun constat sans suite ; aucune suite en retard.')
})

const THEMES = ['Continuité et reprise d\'activité', 'Gestion de crise', 'Exercices, tests et entraînements']
const declaredTheme = (theme, percent, applicable, rated) => ({ theme, percent, applicable, rated })

it('montre, à côté du calculé, le déclaré de la dernière évaluation NIS 2 validée de chaque périmètre, avec les chiffres de l\'API', async () => {
  // Trois thématiques de poids différents : leur moyenne (55,6) n'est pas le score déclaré (14,3), que l'API donne.
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ declared: [
    { perimeterId: 3, perimeterName: 'Siège', index: 48, percent: 14.3, assessment: { id: 14, reference: 'EVA-2026-0014', title: 'Évaluation annuelle', validatedAt: '2026-11-30T10:00:00Z' },
      themes: [declaredTheme(THEMES[0], 66.7, 4, 3), declaredTheme(THEMES[1], null, 2, 0), declaredTheme(THEMES[2], null, 0, 0)] },
    { perimeterId: 4, perimeterName: 'Agences', index: 20, percent: 100, assessment: { id: 15, reference: 'EVA-2026-0015', title: 'Agences', validatedAt: null }, themes: [] },
    { perimeterId: 5, perimeterName: 'Usine', index: null, percent: null, assessment: null, themes: [] }] })))
  renderAt()
  fireEvent.click(await screen.findByRole('tab', { name: 'Calculé et déclaré (NIS 2)' }))
  const siege = screen.getByRole('article', { name: 'Siège' })
  expect(within(siege).getAllByRole('definition').map(d => d.textContent)).toEqual(['48 / 100', '14,3 %'])
  expect(within(siege).getAllByRole('listitem').map(l => l.textContent))
    .toEqual([THEMES[0] + '66,7 % (3 / 4)', THEMES[1] + 'non noté', THEMES[2] + 'sans exigence'])
  expect(within(siege).getByRole('link', { name: 'EVA-2026-0014 Évaluation annuelle' }).getAttribute('href')).toBe('/assessments/14')
  // L'écart se lit dans les deux sens, sans être jugé.
  expect(within(siege).getByText('Écart −34 points')).toBeTruthy()
  expect(within(screen.getByRole('article', { name: 'Agences' })).getByText('Écart +80 points')).toBeTruthy()
  const usine = screen.getByRole('article', { name: 'Usine' })
  expect(within(usine).getByText('Aucune évaluation validée')).toBeTruthy()
  expect(within(usine).getAllByRole('definition').map(d => d.textContent)).toEqual(['Sans objet', '—'])
  expect(within(usine).queryByText(/Écart/)).toBeNull()
})

it('sans opération en cours, le poste de pilotage le dit', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ operations: [] })))
  renderAt()
  expect(await screen.findByText('Aucune opération en cours.')).toBeTruthy()
})

it('sans service, l\'indice est sans objet', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ index: null, weightedLevel: null, highIndex: null, services: [],
    byLevel: LEVELS.map((name, level) => ({ level, name, count: 0 })) })))
  renderAt()
  expect(await screen.findByText('Sans objet : aucun service En service')).toBeTruthy()
  expect(within(tile('Indice de capacité de reconstruction')).getByText('—')).toBeTruthy()
  expect(screen.getByText('Aucun service En service dans ce champ.')).toBeTruthy()
})

it('filtre les priorités par criticité et par niveau, et exporte le tableau filtré', async () => {
  renderAt('/continuity/capacity?criticality=Moyenne')
  await screen.findByText('Priorités')
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0002 Messagerie'])
  fireEvent.change(screen.getByLabelText('Niveau'), { target: { value: '0' } })
  expect(screen.getByText('Aucun service ne répond à ces filtres.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Criticité'), { target: { value: '' } })
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0003 Archives'])
  fireEvent.click(screen.getByRole('button', { name: 'Exporter le tableau (CSV)' }))
  expect(continuity.capacityCsv).toHaveBeenCalledWith({ perimeter: '', criticality: '', level: '0' })
})

it('le gestionnaire d\'un seul périmètre lit son objectif, le modifie et le retire', async () => {
  user = { role: 'Manager' }
  perimeters = [{ id: 3, name: 'Siège', role: 'Manager' }, { id: 4, name: 'Agences', role: 'User' }]
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ target })))
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Modifier l’objectif' }))
  expect(screen.getByText('Objectif de « Siège »')).toBeTruthy()
  // Un seul périmètre géré : pas de choix de périmètre.
  expect(screen.queryByLabelText('Périmètre')).toBeNull()
  expect(within(tile('Objectif')).getByText('60')).toBeTruthy()
  expect(within(tile('Objectif')).getByText(/écart : −37/)).toBeTruthy()
  const panel = screen.getByRole('region', { name: 'Objectif' })
  expect(within(panel).getByText('En cours')).toBeTruthy()
  expect(panel.textContent).toContain('fixé par Hery Rakoto')
  expect(screen.getByLabelText('Indice visé').value).toBe('60')
  expect(screen.getByLabelText('Échéance').value).toBe('2027-03-01')

  // L'écriture faite, la page relit : l'objectif lu change, et la confirmation reste à l'écran.
  continuity.setTarget.mockImplementationOnce(() => {
    continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ target: { ...target, index: 70, gap: -47 } })))
    return Promise.resolve(target)
  })
  // Le panneau de l'objectif recopie l'objectif lu dans ses champs par un effet de montage : on le laisse passer avant de
  // saisir, sinon il peut s'exécuter après la saisie et la recouvrir (main rouge du 2026-12-22, #797 : 60 envoyé pour 70).
  await act(async () => {})
  fireEvent.change(screen.getByLabelText('Indice visé'), { target: { value: '70' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  expect(await within(tile('Objectif')).findByText('70')).toBeTruthy()
  expect(continuity.setTarget).toHaveBeenCalledWith(3, { index: 70, dueOn: '2027-03-01' })
  expect(continuity.capacity).toHaveBeenCalledTimes(2)   // relu après l'écriture
  expect(screen.getByText('Objectif enregistré.')).toBeTruthy()
  expect(screen.getByLabelText('Indice visé').value).toBe('70')

  fireEvent.click(screen.getByRole('button', { name: 'Retirer' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Retirer l’objectif' }))
  expect(await screen.findByText('Objectif retiré.')).toBeTruthy()
  expect(continuity.removeTarget).toHaveBeenCalledWith(3)
  fireEvent.click(screen.getByRole('button', { name: 'Fermer' }))
  expect(screen.queryByRole('region', { name: 'Objectif' })).toBeNull()
})

it('dit l\'objectif en retard, et offre le choix du périmètre à qui en gère plusieurs', async () => {
  perimeters = [{ id: 3, name: 'Siège', role: 'Manager' }, { id: 4, name: 'Agences', role: 'Manager' }]
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ target: { ...target, overdue: true } })))
  renderAt('/continuity/capacity?perimeter=4')
  fireEvent.click(await screen.findByRole('button', { name: 'Modifier l’objectif' }))
  expect(screen.getByText('Objectif de « Agences »')).toBeTruthy()
  expect(continuity.capacity).toHaveBeenCalledWith('4')
  expect(within(tile('Objectif')).getByText('En retard')).toBeTruthy()
  expect(within(screen.getByRole('region', { name: 'Objectif' })).getByText('En retard')).toBeTruthy()
  expect([...screen.getByLabelText('Périmètre').options].map(o => o.textContent)).toEqual(['Tous les périmètres', 'Siège', 'Agences'])
  fireEvent.change(screen.getByLabelText('Périmètre'), { target: { value: '' } })
  expect(await screen.findByText('L’objectif se fixe par périmètre : choisissez un périmètre pour le lire ou le fixer.')).toBeTruthy()
  expect(continuity.capacity).toHaveBeenLastCalledWith('')
})

it('simule un service à un autre niveau sans rien enregistrer, puis efface la simulation', async () => {
  renderAt('/continuity/capacity?perimeter=3')
  await screen.findByText('Priorités')
  const choice = screen.getByLabelText('Simuler le niveau de Messagerie')
  // Le niveau du moment n'est pas proposé.
  expect([...choice.options].map(o => o.value)).toEqual(['', '0', '1', '3', '4', '5'])
  fireEvent.change(choice, { target: { value: '4' } })
  expect(await screen.findByText('37')).toBeTruthy()
  expect(continuity.simulate).toHaveBeenCalledWith('3', [{ serviceId: 2, level: 4 }])
  const result = screen.getByText('Simulation').closest('.notice')
  expect(result.textContent).toContain('1 service porté à un autre niveau')
  expect(result.textContent).toContain('indice 23 → 37 (+14)')
  expect(result.textContent).toContain('Rien n’est enregistré.')
  expect(continuity.setTarget).not.toHaveBeenCalled()

  fireEvent.click(screen.getByRole('button', { name: 'Effacer la simulation' }))
  expect(screen.queryByText('Simulation')).toBeNull()
  expect(choice.value).toBe('')
})

it('donne l\'écart simulé à l\'objectif du périmètre', async () => {
  continuity.simulate.mockImplementation(() => Promise.resolve({ index: 23, simulatedIndex: 40, gain: 17, target: { index: 60, gap: -37, simulatedGap: -20 } }))
  renderAt('/continuity/capacity?perimeter=3')
  await screen.findByText('Priorités')
  fireEvent.change(screen.getByLabelText('Simuler le niveau de Archives'), { target: { value: '1' } })
  const result = (await screen.findByText('Simulation')).closest('.notice')
  expect(result.textContent).toContain('écart à l’objectif de 60 : −37 → −20')
})

it('relit toutes les 60 secondes tant que la page est à l\'écran, et dit quand le serveur ne répond plus', async () => {
  vi.useFakeTimers()
  renderAt()
  await act(async () => { await vi.advanceTimersByTimeAsync(0) })
  expect(screen.getByText(/^Lu à /)).toBeTruthy()
  expect(continuity.capacity).toHaveBeenCalledTimes(1)

  // Une minute plus tard : nouvelle lecture, sans recharger la page.
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ index: 31 })))
  await act(async () => { await vi.advanceTimersByTimeAsync(PERIOD_MS) })
  expect(continuity.capacity).toHaveBeenCalledTimes(2)
  expect(within(tile('Indice de capacité de reconstruction')).getByText('31')).toBeTruthy()

  // La page hors de l'écran ne relit pas ; de retour après plus d'une minute, elle relit aussitôt.
  Object.defineProperty(document, 'hidden', { configurable: true, value: true })
  await act(async () => { await vi.advanceTimersByTimeAsync(3 * PERIOD_MS) })
  expect(continuity.capacity).toHaveBeenCalledTimes(2)
  Object.defineProperty(document, 'hidden', { configurable: true, value: false })
  await act(async () => { document.dispatchEvent(new Event('visibilitychange')); await vi.advanceTimersByTimeAsync(0) })
  expect(continuity.capacity).toHaveBeenCalledTimes(3)

  // Le serveur ne répond plus : les dernières données restent, dites périmées.
  continuity.capacity.mockImplementation(() => Promise.reject(new Error('Une erreur est survenue (503)')))
  await act(async () => { await vi.advanceTimersByTimeAsync(PERIOD_MS) })
  expect(screen.getByText(/Le serveur ne répond plus \(Une erreur est survenue \(503\)\)\. Les données affichées datent de/)).toBeTruthy()
  expect(within(tile('Indice de capacité de reconstruction')).getByText('31')).toBeTruthy()

  // Il répond de nouveau : l'avertissement tombe.
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity()))
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Relire maintenant' })); await vi.advanceTimersByTimeAsync(0) })
  expect(screen.queryByText(/Le serveur ne répond plus/)).toBeNull()
})

it('à la première lecture en échec, dit l\'erreur sans rien afficher d\'autre', async () => {
  continuity.capacity.mockImplementation(() => Promise.reject(new Error('Accès réservé')))
  renderAt()
  expect((await screen.findByRole('alert')).textContent).toBe('Accès réservé')
  expect(screen.queryByText('Priorités')).toBeNull()
})

it('#801 : les filtres des priorités côte à côte, la matrice qui tient en 1 024 px, la colonne Service lisible', async () => {
  const { readFileSync } = await import('node:fs')
  const { resolve } = await import('node:path')
  const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
  renderAt()
  await screen.findByText('Indice de capacité de reconstruction')
  // Un `select` prend toute la ligne par défaut : dans l'en-tête d'une carte, il garde sa largeur.
  expect(screen.getByRole('combobox', { name: 'Criticité' }).closest('.card-head .toolbar')).toBeTruthy()
  expect(css).toMatch(/^\.card-head \.toolbar select \{ width: auto; \}$/m)
  // La matrice : colonnes de chiffres resserrées, dans la plus large des deux colonnes.
  const matrix = screen.getByRole('table', { name: 'Nombre de services par criticité et par niveau de préparation' })
  expect(matrix.classList.contains('matrix')).toBe(true)
  expect(matrix.closest('.report-grid').classList.contains('split')).toBe(true)
  expect(css).toMatch(/^table\.matrix :is\(th, td\) \{ padding-left: 6px; padding-right: 6px; text-align: center; \}$/m)
  // Les priorités : la colonne Service garde une largeur minimale quand le tableau a la place.
  expect(screen.getByRole('table', { name: 'Priorités' }).classList.contains('capacity-priorities')).toBe(true)
  expect(css).toMatch(/^@container \(min-width: 861px\) \{ table\.capacity-priorities \[data-cell="title"\] \{ min-width: 11rem; \} \}$/m)
})

it('la matrice Criticité × Niveau et les barres de niveau filtrent les priorités au clic, et Tout afficher réinitialise', async () => {
  renderAt()
  await screen.findByText('Priorités')
  // Clic sur la cellule (Élevée, niveau 1) : seule Paie reste.
  const cell = screen.getByRole('button', { name: 'Élevée, niveau 1 : 1 service' })
  fireEvent.click(cell)
  expect(cell.getAttribute('aria-pressed')).toBe('true')
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0001 Paie'])
  // Clic sur la barre du niveau 2 : bascule sur Messagerie.
  fireEvent.click(screen.getByRole('button', { name: /2 · Cadré/ }))
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0002 Messagerie'])
  // Tout afficher retire les filtres.
  fireEvent.click(screen.getByRole('button', { name: 'Tout afficher' }))
  expect(rows()).toHaveLength(3)
})

it('ouvre le détail d’un service au-dessus du tableau, y met le focus, simule le niveau suivant et rend le focus', async () => {
  renderAt('/continuity/capacity?perimeter=3')
  await screen.findByText('Priorités')
  const open = screen.getByRole('button', { name: 'Détail de Messagerie' })
  fireEvent.click(open)
  const panel = screen.getByRole('complementary', { name: 'Détail du service' })
  // Sur un cadre étroit, le détail se lit avant la liste : il la précède dans la page, et le focus y est.
  expect(panel.compareDocumentPosition(screen.getByRole('table', { name: 'Priorités' })) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  expect(document.activeElement).toBe(within(panel).getByRole('button', { name: 'Fermer le détail' }))
  expect(within(panel).getByText('Sans durée de reconstruction : CI-2026-0007 srv-mail.')).toBeTruthy()
  expect(within(panel).getByRole('link', { name: 'Cartographie' }).getAttribute('href')).toBe('/configuration/map?service=2')

  fireEvent.click(within(panel).getByRole('button', { name: 'Simuler au niveau 3' }))
  expect(await screen.findByText(/Projection simulée/)).toBeTruthy()
  expect(continuity.simulate).toHaveBeenCalledWith('3', [{ serviceId: 2, level: 3 }])

  // Échap dans la recherche ne ferme pas le détail ; dans le détail, si, et le focus revient au bouton.
  fireEvent.keyDown(screen.getByLabelText('Filtrer par service ou référence'), { key: 'Escape' })
  expect(screen.getByRole('complementary', { name: 'Détail du service' })).toBeTruthy()
  fireEvent.keyDown(panel, { key: 'Escape' })
  expect(screen.queryByRole('complementary', { name: 'Détail du service' })).toBeNull()
  expect(document.activeElement).toBe(open)
})

it('un clic sur la ligne ouvre le détail, un clic sur ses champs non', async () => {
  renderAt('/continuity/capacity?perimeter=3')
  await screen.findByText('Priorités')
  fireEvent.click(screen.getByLabelText('Simuler le niveau de Archives'))
  expect(screen.queryByRole('complementary', { name: 'Détail du service' })).toBeNull()
  fireEvent.click(within(rows()[2]).getByText('Faible'))
  expect(within(screen.getByRole('complementary', { name: 'Détail du service' })).getByText('Archives')).toBeTruthy()
})

it('la recherche ignore les accents, et l’export dit ce qu’il ne suit pas', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ services: [...capacity().services, service(4, 'Téléphonie', 'Élevée', 1, 'RTO à fixer.', 10)] })))
  renderAt()
  await screen.findByText('Priorités')
  expect(screen.queryByText(/L’export CSV suit/)).toBeNull()
  fireEvent.change(screen.getByLabelText('Filtrer par service ou référence'), { target: { value: 'tele' } })
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0004 Téléphonie'])
  expect(screen.getByText('1 / 4 services')).toBeTruthy()
  expect(screen.getByText('L’export CSV suit le périmètre, la criticité et le niveau, pas la recherche ni les preuves à confirmer.')).toBeTruthy()
})

it('la dernière preuve confirmée, le filtre des preuves tombe et la liste revient entière', async () => {
  const proven = { ...service(4, 'Annuaire', 'Élevée', 5, '', null, 4), missing: [], proofToConfirm: true }
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ services: [...capacity().services, proven] })))
  renderAt()
  fireEvent.click(await screen.findByRole('button', { name: 'Preuves à confirmer (1)' }))
  expect(rows()).toHaveLength(1)
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ services: [...capacity().services, { ...proven, proofToConfirm: false }] })))
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Relire maintenant' })) })
  expect(rows()).toHaveLength(4)
})

it('propose des raccourcis de simulation guidée (chemin minimal vers l’objectif et +1 sur Élevée < 3) via l’API', async () => {
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({ target })))
  continuity.simulate.mockImplementation(() => Promise.resolve({ index: 23, simulatedIndex: 60, gain: 37, simulatedWeightedLevel: 3.0, target: { index: 60, gap: -37, simulatedGap: 0 } }))
  renderAt('/continuity/capacity?perimeter=3')
  await screen.findByText('Priorités')

  fireEvent.click(screen.getByRole('button', { name: 'Chemin minimal vers l’objectif (60)' }))
  expect(await screen.findByText(/Simulé : 3,0 \/ 5/)).toBeTruthy()
  expect(continuity.simulate).toHaveBeenCalledWith('3', expect.arrayContaining([{ serviceId: 1, level: 5 }]))

  fireEvent.click(screen.getByRole('button', { name: '+1 niv. sur Élevée < 3' }))
  expect(continuity.simulate).toHaveBeenLastCalledWith('3', [{ serviceId: 1, level: 2 }])
})

it('filtre par recherche texte et par preuves à confirmer depuis le rail de santé, et bascule vers l’onglet Évolution sans double lecture', async () => {
  const proven = { ...service(4, 'Annuaire', 'Élevée', 5, '', null, 4), missing: [], proofToConfirm: true }
  continuity.capacity.mockImplementation(() => Promise.resolve(capacity({
    proofs: { expected: 2, proven: 1, withinRto: 1, toConfirm: 1 }, services: [...capacity().services, proven],
  })))
  renderAt()
  await screen.findByText('Priorités')

  // Filtre « Preuves à confirmer » depuis la tuile des preuves.
  await signal('Preuves \\(12 mois\\)')
  fireEvent.click(screen.getByRole('button', { name: 'Filtrer à confirmer (1)' }))
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0004 Annuaire'])
  fireEvent.click(screen.getByRole('button', { name: 'Afficher tous les services' }))

  // Recherche texte sur les priorités.
  fireEvent.change(screen.getByLabelText('Filtrer par service ou référence'), { target: { value: 'arch' } })
  expect(rows().map(r => r.querySelector('a').textContent)).toEqual(['SVC-2026-0003 Archives'])

  // Onglet Évolution : réutilise l'historique préchargé (1 seul appel API).
  expect(continuity.history).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByRole('tab', { name: 'Évolution sur 12 mois' }))
  expect(await screen.findByRole('region', { name: 'Évolution' })).toBeTruthy()
  expect(continuity.history).toHaveBeenCalledTimes(1)
})
