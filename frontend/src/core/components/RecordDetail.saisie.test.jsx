import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

// Chantier F15, étape 1b, sur la fiche cible (étape 6) : saisie protégée dans un bloc (constat 39)
// et encadrés urgents sous l'en-tête, avant les informations (constats 40, 49, 57, 64).
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Manager' }),
  api: { links: { list: () => Promise.resolve([]) } },
}))

let record
const update = vi.fn()
const config = {
  title: 'Incidents', basePath: '/incidents', linkType: 'incident',
  statuses: [{ value: 'Nouveau' }, { value: 'En cours' }],
  fields: [
    { key: 'title', label: 'Titre', required: true },
    { key: 'impact', label: 'Impact', type: 'select', options: ['Faible', 'Élevé'], required: true },
  ],
  api: {
    get: () => Promise.resolve({ ...record }),
    update: (...a) => update(...a),
    transitions: () => Promise.resolve({ Nouveau: ['En cours'], 'En cours': [] }),
  },
}
const base = { id: 7, reference: 'INC-2026-0007', title: 'Messagerie lente', impact: 'Faible', status: 'Nouveau',
  perimeterId: 1, createdByDisplayName: 'U', createdAt: '2026-11-30T08:00:00Z' }

beforeEach(() => { record = { ...base }; update.mockReset() })
afterEach(() => { cleanup(); vi.restoreAllMocks() })

const renderDetail = () => render(
  <MemoryRouter initialEntries={['/incidents/7']}>
    <Routes>
      <Route path="/incidents/:id" element={
        <RecordDetail config={config} urgent={(r, reload) => (
          <div className="card"><p>Panne probable</p><button type="button" onClick={reload}>Rattacher</button></div>)} />} />
      <Route path="/incidents" element={<p>Registre des incidents</p>} />
    </Routes>
  </MemoryRouter>
)
const titre = () => screen.getByLabelText('Titre *')
/** Ouvre le bloc des informations et y change le titre. */
const saisir = async () => {
  fireEvent.click(await screen.findByRole('button', { name: 'Modifier : Informations' }))
  fireEvent.change(titre(), { target: { value: 'Messagerie indisponible' } })
}

it('constat 39 : la saisie d’un bloc survit au rechargement de la fiche par un encadré ; les autres champs suivent', async () => {
  renderDetail()
  await saisir()
  record = { ...base, impact: 'Élevé' }   // l'action de l'encadré a changé l'impact
  fireEvent.click(screen.getByRole('button', { name: 'Rattacher' }))
  await waitFor(() => expect(screen.getByLabelText('Impact *').value).toBe('Élevé'))
  expect(titre().value).toBe('Messagerie indisponible')
  expect(screen.getByText('Modifications non enregistrées.')).toBeTruthy()
  // Enregistrer part de l'enregistrement rechargé : l'impact de l'encadré n'est pas écrasé.
  update.mockImplementation((id, dto) => Promise.resolve({ ...record, ...dto }))
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][1]).toMatchObject({ title: 'Messagerie indisponible', impact: 'Élevé', status: 'Nouveau' })
})

it('constat 39 : changer d’onglet ne perd pas la saisie du bloc', async () => {
  renderDetail()
  await saisir()
  fireEvent.click(screen.getByRole('tab', { name: 'Liens' }))
  fireEvent.click(screen.getByRole('tab', { name: 'Informations' }))
  expect(titre().value).toBe('Messagerie indisponible')
  expect(screen.getByText('Modifications non enregistrées.')).toBeTruthy()
})

it('constats 40, 49 : l’encadré urgent vient sous l’en-tête, avant les onglets et les informations', async () => {
  renderDetail()
  const encadre = await screen.findByText('Panne probable')
  const modifier = await screen.findByRole('button', { name: 'Modifier : Informations' })
  const onglets = screen.getByRole('tablist')
  expect(encadre.compareDocumentPosition(modifier) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  expect(encadre.compareDocumentPosition(onglets) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
})

it('constat 39 : quitter une fiche dont un bloc est modifié demande confirmation ; plus après l’enregistrement', async () => {
  const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false)
  renderDetail()
  await saisir()
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(titre().value).toBe('Messagerie indisponible')   // on reste sur la fiche

  update.mockImplementation((id, dto) => { record = { ...record, ...dto }; return Promise.resolve({ ...record }) })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(screen.queryByText('Modifications non enregistrées.')).toBeNull())
  expect(await screen.findByText('Modifications enregistrées.')).toBeTruthy()
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(await screen.findByText('Registre des incidents')).toBeTruthy()
})
