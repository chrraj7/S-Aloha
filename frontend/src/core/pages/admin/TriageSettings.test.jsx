import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import TriageSettings from './TriageSettings'

const defaults = { neighbours: 10, minVoters: 3, minSharePercent: 50, correlationWindowMinutes: 60, outageThreshold: 3,
  correlationMinSimilarity: 0.6, suggestCategory: true, suggestService: true, suggestGroup: true, suggestImpact: true, suggestOutage: true }
const field = (f, extra) => ({ field: f, label: { category: 'Category', serviceId: 'Service', owner: 'Assignment group', impact: 'Impact' }[f],
  decided: 0, accepted: 0, corrected: 0, rejected: 0, left: 0, pending: 0, acceptedShare: 0, correctedShare: 0, rejectedShare: 0, leftShare: 0, ...extra })
const metrics = { windows: [
  { days: 30, fields: [field('category', { decided: 6, acceptedShare: 33, correctedShare: 17, rejectedShare: 17, leftShare: 33, pending: 1 }),
    field('serviceId'), field('owner', { decided: 4, correctedShare: 75 }), field('impact')] },
  { days: 90, fields: [field('category', { decided: 9, acceptedShare: 44 }), field('serviceId'), field('owner'), field('impact')] },
] }
const save = vi.fn(s => Promise.resolve(s))
vi.mock('../../../api', () => ({
  api: { admin: {
    featureSettings: () => Promise.resolve(defaults),
    saveFeatureSettings: (...a) => save(...a),
    triageMetrics: () => Promise.resolve(metrics),
  } },
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })

it('TRI-13 : les réglages se lisent, se modifient et s’enregistrent, chaque suggestion activable à part', async () => {
  render(<TriageSettings />)
  const neighbours = await screen.findByLabelText('Voting neighbours')
  expect(neighbours.value).toBe('10')
  expect(neighbours.getAttribute('min')).toBe('5')
  expect(neighbours.getAttribute('max')).toBe('20')
  fireEvent.change(neighbours, { target: { value: '15' } })
  const switches = within(screen.getByRole('group', { name: 'Suggestions proposed' })).getAllByRole('checkbox')
  // Case et libellé sur une ligne (.check) : un libellé ordinaire met la case en pleine largeur, au-dessus du texte.
  expect(switches.length > 0 && switches.every(c => c.closest('label').className === 'check')).toBe(true)
  fireEvent.click(screen.getByLabelText('Assignment group'))
  fireEvent.click(screen.getByText('Save the settings'))
  await waitFor(() => expect(save).toHaveBeenCalled())
  expect(save.mock.calls[0]).toEqual(['assisted-ticket-triage', { ...defaults, neighbours: 15, suggestGroup: false }])
  expect(await screen.findByText('Settings saved.')).toBeTruthy()
})

it('TRI-13 : un réglage hors de ses bornes est refusé par l’API, le message s’affiche', async () => {
  save.mockImplementationOnce(() => Promise.reject(new Error('Voisins: de 5 à 20.')))
  render(<TriageSettings />)
  fireEvent.click(await screen.findByText('Save the settings'))
  expect((await screen.findByRole('alert')).textContent).toBe('Voisins: de 5 à 20.')
})

it('TRI-10 : la mesure par champ sur 30 et 90 jours ; un champ surtout corrigé est signalé', async () => {
  render(<TriageSettings />)
  expect(await screen.findAllByText('33 %', { selector: 'td' })).toHaveLength(2)   // acceptées et laissées
  const rows = screen.getAllByRole('row')
  expect(rows[1].textContent).toContain('Category')
  expect(rows[1].textContent).toContain('6')
  // Groupe responsable : 75 % de corrigées sur 30 jours, à couper peut-être (TRI-13).
  expect(screen.getByText('Mostly corrected: consider switching this suggestion off.').closest('tr').textContent).toContain('Assignment group')
  // Constat 90 : un choix de période (boutons à bascule), pas des onglets.
  expect(screen.getByRole('group', { name: 'Measurement period' })).toBeTruthy()
  expect(screen.getByRole('button', { name: '30 days' }).getAttribute('aria-pressed')).toBe('true')
  expect(screen.queryByRole('tab', { name: '90 days' })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: '90 days' }))
  expect(await screen.findByText('44 %', { selector: 'td' })).toBeTruthy()
  expect(screen.queryByText(/Surtout corrigée/)).toBeNull()
})
