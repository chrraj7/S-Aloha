import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'

// #943 (option A de la décision du 2027-01-02) : un retrait d'un clic se confirme, l'élément nommé, bouton au
// rouge ; « Annuler » ne retire rien.
const removeLink = vi.fn(() => Promise.resolve(null))
const removeRelation = vi.fn(() => Promise.resolve(null))
const removeFreeze = vi.fn(() => Promise.resolve(null))
const removeEvidence = vi.fn(() => Promise.resolve(null))
const ci = { id: 3, reference: 'CI-2026-0003', title: 'srv-web-01', status: 'En service', ciType: 'Serveur', environment: 'Production',
  ownerType: 'User', ownerId: 'gest', ownerDisplayName: 'Gestionnaire', perimeterId: 1, createdByDisplayName: 'U',
  createdAt: '2026-11-30T08:00:00Z', lastVerifiedAt: null, attributes: {},
  outgoing: [{ id: 12, sourceId: 3, targetId: 4, target: { id: 4, reference: 'CI-2026-0004', title: 'srv-bdd-01', ciType: 'Serveur', status: 'En service' }, type: 'Dépend de' }],
  incoming: [] }
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'gest', role: 'Manager' }),
  api: {
    features: () => Promise.resolve([]),
    links: {
      list: () => Promise.resolve([{ linkId: 21, type: 'problem', id: 8, reference: 'PRB-2026-0008', title: 'Fuite mémoire', status: 'En analyse' }]),
      remove: (...a) => removeLink(...a),
    },
    configurationItems: { get: () => Promise.resolve({ ...ci }), transitions: () => Promise.resolve({}),
      attributeTypes: () => Promise.resolve([]), impact: () => Promise.resolve({ downstream: [], upstream: [], services: [] }),
      removeRelation: (...a) => removeRelation(...a) },
    discovery: { staging: { list: () => Promise.resolve([]) } },
    perimeters: { mine: () => Promise.resolve([{ id: 1, name: 'Siège', role: 'Manager' }]) },
    services: { list: () => Promise.resolve([]) },
    comments: { list: () => Promise.resolve({ comments: [] }) },
    attachments: { list: () => Promise.resolve({ enabled: false, items: [] }) },
    changeFreezes: {
      list: () => Promise.resolve([{ id: 31, reason: 'Clôture comptable', start: '2027-01-29T18:00:00Z', end: '2027-02-02T06:00:00Z' }]),
      remove: (...a) => removeFreeze(...a),
    },
    assessments: {
      questionnaire: () => Promise.resolve({ referentialVersion: 'ReCyF v2.5', objectives: [{
        id: 1, title: 'Recensement des systèmes d\'information', pillar: 'Gouvernance',
        themes: [{ theme: 'Recensement des SI', requirements: [
          { id: 11, code: '1.1-EI/EE', isoControls: '27002:2022-5.9', text: null, score: null, notApplicable: false, justification: '',
            evidence: [{ id: 2, targetType: 'change', targetId: 7, reference: 'CHG-2026-0007', title: 'Inventaire' }] },
        ] }] }] }),
      removeEvidence: (...a) => removeEvidence(...a),
    },
  },
}))
vi.mock('../usePerimeters', () => ({ default: () => [{ id: 1, name: 'Siège', role: 'Manager' }], perimeterName: () => 'Siège' }))
vi.mock('../useManagesPerimeter', () => ({ default: () => true }))
vi.mock('../useManagerOn', () => ({ default: () => true }))
const { default: LinkedItems } = await import('./LinkedItems')
const { default: ConfigurationItemDetail } = await import('../../modules/service-configuration-management/pages/ConfigurationItemDetail')
const { Freezes } = await import('../../modules/change-enablement/pages/ChangeSchedule')
const { default: Questionnaire } = await import('../../modules/compliance-assessment/components/Questionnaire')
afterEach(() => { cleanup(); vi.clearAllMocks() })

/** Annuler d'abord (rien n'est retiré), puis confirmer par le bouton rouge. */
async function annulerPuisConfirmer(button, title, removed, ...args) {
  fireEvent.click(button)
  let box = await screen.findByRole('alertdialog', { name: title })
  fireEvent.click(within(box).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(removed).not.toHaveBeenCalled()
  fireEvent.click(button)
  box = await screen.findByRole('alertdialog', { name: title })
  const ok = within(box).getByRole('button', { name: 'Retirer' })
  expect(ok.classList.contains('danger')).toBe(true)
  fireEvent.click(ok)
  await waitFor(() => expect(removed).toHaveBeenCalledWith(...args))
}

it('#943 : la croix d’un lien demande confirmation et nomme l’élément lié', async () => {
  render(<MemoryRouter><LinkedItems type="incident" id={7} /></MemoryRouter>)
  await annulerPuisConfirmer(await screen.findByRole('button', { name: 'Retirer le lien vers PRB-2026-0008' }),
    'Retirer le lien vers PRB-2026-0008 « Fuite mémoire » ?', removeLink, 21)
})

it('#943 : la croix d’une relation de CI demande confirmation et nomme la relation', async () => {
  render(<MemoryRouter initialEntries={['/configuration/3']}>
    <Routes><Route path="/configuration/:id" element={<ConfigurationItemDetail />} /></Routes></MemoryRouter>)
  fireEvent.click(await screen.findByRole('tab', { name: /Relations et impact/ }))
  await annulerPuisConfirmer(await screen.findByRole('button', { name: 'Retirer la relation avec CI-2026-0004' }),
    'Retirer la relation « dépend de » vers CI-2026-0004 ?', removeRelation, 12)
})

it('#943 : le retrait d’une période de gel demande confirmation et nomme la période', async () => {
  render(<Freezes />)
  await screen.findByText('Clôture comptable')
  await annulerPuisConfirmer(screen.getByRole('button', { name: 'Retirer' }),
    'Retirer la période de gel « Clôture comptable » ?', removeFreeze, 31)
})

it('#943 : la croix d’une preuve demande confirmation et nomme la preuve', async () => {
  render(<MemoryRouter><Questionnaire assessment={{ id: 5, status: 'En cours', entityCategory: 'Entité importante' }} onChanged={() => {}} /></MemoryRouter>)
  fireEvent.click(await screen.findByText(/Recensement des systèmes/))
  await annulerPuisConfirmer(screen.getByRole('button', { name: 'Retirer la preuve CHG-2026-0007' }),
    'Retirer la preuve CHG-2026-0007 « Inventaire » ?', removeEvidence, 5, 2)
})
