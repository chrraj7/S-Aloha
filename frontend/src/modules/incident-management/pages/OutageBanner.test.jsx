import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { OutageBanner } from './IncidentDetail'

let outage = null
const setParent = vi.fn(() => Promise.resolve({}))
const update = vi.fn(() => Promise.resolve({}))
const parentRecord = { id: 4, title: 'Messagerie coupée', status: 'In progress', impact: 'High', isMajor: false, occurredAt: null }
vi.mock('../../../api', () => ({
  getUser: () => ({ role: 'Manager' }),
  api: {
    incidents: {
      triage: () => Promise.resolve({ outage }),
      setParent: (...a) => setParent(...a),
      get: () => Promise.resolve(parentRecord),
      update: (...a) => update(...a),
    },
  },
}))
afterEach(() => { cleanup(); vi.clearAllMocks(); outage = null })

const config = {
  fields: [{ key: 'title', label: 'Titre' }, { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'Medium', 'High'] },
    { key: 'isMajor', label: 'Gravité', type: 'checkbox' }],
  keep: r => ({ occurredAt: r.occurredAt }),
}
const page = (incident = { id: 7, parentId: null, updatedAt: 'x' }, reload = () => {}) =>
  render(<MemoryRouter><OutageBanner incident={incident} config={config} reload={reload} /></MemoryRouter>)

const group = (extra = {}) => ({
  id: 1, since: new Date().toISOString(), count: 4, basis: 'service', service: { id: 2, title: 'Messagerie' }, reasons: '4 incidents ouverts sur le service Messagerie',
  members: [{ id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', status: 'In progress' }, { id: 7, reference: 'INC-2026-0007', title: 'Outlook muet', status: 'New' }],
  parent: { id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', isMajor: false }, canDeclareMajor: false, ...extra,
})

it('TRI-07 : bandeau « 4 incidents ouverts sur Messagerie depuis… », membres, rattacher au parent (INC-16)', async () => {
  outage = group()
  const reload = vi.fn()
  page(undefined, reload)
  expect(await screen.findByText(/4 incidents ouverts sur Messagerie depuis \d\d:\d\d/)).toBeTruthy()
  expect(screen.getByText('INC-2026-0004').closest('a').getAttribute('href')).toBe('/incidents/4')
  expect(screen.queryByText(/incident majeur/)).toBeNull()   // pas gestionnaire
  fireEvent.click(screen.getByText('Rattacher à INC-2026-0004'))
  await waitFor(() => expect(reload).toHaveBeenCalled())
  expect(setParent).toHaveBeenCalledWith(7, 'INC-2026-0004')
})

it('TRI-07 : un gestionnaire déclare le parent majeur (INC-13) ; le parent lui-même ne se rattache pas', async () => {
  outage = group({ canDeclareMajor: true })
  page({ id: 4, parentId: null, updatedAt: 'x' })
  fireEvent.click(await screen.findByText('Déclarer INC-2026-0004 incident majeur'))
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(update.mock.calls[0][0]).toBe(4)
  expect(update.mock.calls[0][1]).toMatchObject({ isMajor: true, title: 'Messagerie coupée', status: 'In progress', impact: 'High' })
  expect(screen.queryByText(/Rattacher à/)).toBeNull()
})

it('TRI-07 : sans panne probable, pas de bandeau ; lien par le sens dit autrement', async () => {
  page()
  await waitFor(() => expect(screen.queryByLabelText('Panne probable')).toBeNull())
  cleanup()
  outage = group({ basis: 'meaning', service: null, count: 3 })
  page()
  expect(await screen.findByText(/3 incidents ouverts aux descriptions proches depuis/)).toBeTruthy()
})

it('le bandeau porte un ton d’alerte : rouge tant que le parent n’est pas majeur, ambre ensuite ; les statuts sont des badges', async () => {
  outage = group()
  page()
  const banner = await screen.findByLabelText('Panne probable')
  // Le ton se lit dans la classe (la marge au-dessus passe par `gap-above`).
  expect([...banner.classList].sort()).toEqual(['bad', 'card', 'gap-above', 'notice'])
  // Un statut inconnu de la configuration garde un ton (StatusBadge), plus un badge nu.
  expect(within(banner).getByText('In progress').className).toMatch(/^badge t-/)
  cleanup()
  outage = group({ parent: { id: 4, reference: 'INC-2026-0004', title: 'Messagerie coupée', isMajor: true } })
  page()
  expect([...(await screen.findByLabelText('Panne probable')).classList].sort()).toEqual(['card', 'gap-above', 'notice', 'warn'])
})
