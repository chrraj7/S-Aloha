import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import RecordDetail from './RecordDetail'

// Chantier F15, étape 1b : saisie protégée (constat 39) et encadrés urgents au-dessus du
// formulaire (constats 40, 49, 57, 64).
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

it('constat 39 : la saisie survit au rechargement de la fiche par un encadré ; les autres champs suivent', async () => {
  renderDetail()
  fireEvent.change(await screen.findByLabelText('Titre *'), { target: { value: 'Messagerie indisponible' } })
  record = { ...base, impact: 'Élevé' }   // l'action de l'encadré a changé l'impact
  fireEvent.click(screen.getByRole('button', { name: 'Rattacher' }))
  await waitFor(() => expect(screen.getByLabelText('Impact *').value).toBe('Élevé'))
  expect(titre().value).toBe('Messagerie indisponible')
  expect(screen.getByRole('status').textContent).toBe('Modifications non enregistrées.')
})

it('constat 39 : changer d’onglet ne perd pas la saisie', async () => {
  renderDetail()
  fireEvent.change(await screen.findByLabelText('Titre *'), { target: { value: 'Messagerie indisponible' } })
  fireEvent.click(screen.getByRole('tab', { name: 'Liens' }))
  fireEvent.click(screen.getByRole('tab', { name: 'Informations' }))
  expect(titre().value).toBe('Messagerie indisponible')
})

it('constats 40, 49 : l’encadré urgent vient avant le formulaire', async () => {
  renderDetail()
  const encadre = await screen.findByText('Panne probable')
  const enregistrer = screen.getByRole('button', { name: 'Enregistrer' })
  expect(encadre.compareDocumentPosition(enregistrer) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
})

it('constat 39 : quitter une fiche modifiée demande confirmation ; plus après l’enregistrement', async () => {
  const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false)
  renderDetail()
  fireEvent.change(await screen.findByLabelText('Titre *'), { target: { value: 'Messagerie indisponible' } })
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(titre().value).toBe('Messagerie indisponible')   // on reste sur la fiche

  update.mockImplementation((id, dto) => { record = { ...record, ...dto }; return Promise.resolve({ ...record }) })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(screen.queryByText('Modifications non enregistrées.')).toBeNull())
  fireEvent.click(screen.getByRole('link', { name: '← Incidents' }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(await screen.findByText('Registre des incidents')).toBeTruthy()
})
