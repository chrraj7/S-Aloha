import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'

const settings = {
  name: 'Mairie', shortName: '', loginMessage: '', support: { email: '', phone: '', url: '' }, logos: { clair: null, sombre: null },
  timeZone: 'Europe/Paris', defaultWorkingDays: '1,2,3,4,5', defaultOpeningTime: '08:00', defaultClosingTime: '18:00', defaultHolidays: '',
  digestTime: '07:00', localNow: '2026-12-12T15:04:12', updatedAt: null, updatedBy: null, problem: null,
}
const saveOrganisation = vi.fn(dto => Promise.resolve({ ...settings, ...dto }))
const saveLogo = vi.fn(() => Promise.resolve({ clair: null, sombre: null }))
vi.mock('../../../api', () => ({
  api: { admin: {
    organisation: () => Promise.resolve(settings),
    saveOrganisation: (...a) => saveOrganisation(...a),
    saveOrganisationLogo: (...a) => saveLogo(...a), removeOrganisationLogo: vi.fn(),
  } },
}))
vi.mock('../../organisation', () => ({ loadOrganisation: vi.fn() }))
vi.mock('../../components/OrganisationBrand', () => ({
  LoginIdentity: () => null, OrganisationLogo: () => null, PanelBrand: () => null, SupportContact: () => null,
}))

const { default: Organisation } = await import('./Organisation')
afterEach(() => { cleanup(); vi.clearAllMocks() })

// Audit de design, A53 : une page, un seul « Enregistrer » ; il n'envoie que ce qui a changé.
it('A53 : un seul bouton, inactif sans modification, qui enregistre l’identité et l’heure modifiées', async () => {
  render(<Organisation />)
  const name = await screen.findByLabelText('Nom de l’organisation')
  const save = screen.getByRole('button', { name: 'Enregistrer' })
  expect(screen.getAllByRole('button', { name: /^Enregistrer/ })).toHaveLength(1)
  expect(save.disabled).toBe(true)
  expect(screen.getByText('Aucune modification.')).toBeTruthy()

  fireEvent.change(name, { target: { value: 'Mairie de Papeete' } })
  expect(screen.getByText('Modifié : identité.')).toBeTruthy()
  fireEvent.click(save)
  await waitFor(() => expect(saveOrganisation).toHaveBeenCalledTimes(1))
  // Seule l'identité part : l'heure, intacte, n'est pas renvoyée.
  expect(saveOrganisation.mock.calls[0][0]).toMatchObject({ name: 'Mairie de Papeete' })
  expect(saveOrganisation.mock.calls[0][0]).not.toHaveProperty('timeZone')
  expect(await screen.findByText('Réglages enregistrés : identité.')).toBeTruthy()
  expect(save.disabled).toBe(true)

  fireEvent.change(screen.getByLabelText('Nom court'), { target: { value: 'Papeete' } })
  fireEvent.change(screen.getByLabelText('Résumé quotidien des courriels'), { target: { value: '06:30' } })
  expect(screen.getByText('Modifié : identité, heure.')).toBeTruthy()
  fireEvent.click(save)
  await waitFor(() => expect(saveOrganisation).toHaveBeenCalledTimes(3))
  expect(saveOrganisation.mock.calls[2][0]).toMatchObject({ digestTime: '06:30', timeZone: 'Europe/Paris' })
  expect(await screen.findByText('Réglages enregistrés : identité, heure.')).toBeTruthy()
})

it('A53 : un refus de l’API laisse la carte modifiée et le dit', async () => {
  saveOrganisation.mockImplementationOnce(() => Promise.reject(new Error('Fuseau inconnu.')))
  render(<Organisation />)
  fireEvent.change(await screen.findByLabelText('Fuseau horaire'), { target: { value: 'Mars/Olympus' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  expect(await screen.findByText('Fuseau inconnu.')).toBeTruthy()
  expect(screen.getByText('Enregistrement refusé : voir le message de la carte.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Enregistrer' }).disabled).toBe(false)
})

// A50 : un logo se dépose par un bouton, appliqué aussitôt (et la page le dit).
it('A50 : le logo se choisit par un bouton ; le dépôt s’applique sans « Enregistrer »', async () => {
  render(<Organisation />)
  const input = await screen.findByLabelText('Logo pour fond clair')
  expect(input.hidden).toBe(true)
  expect(screen.getAllByRole('button', { name: 'Déposer un logo' })).toHaveLength(2)
  expect(screen.getByText(/s’applique aussitôt, sans passer par « Enregistrer »/)).toBeTruthy()
  const file = new File(['x'], 'logo.png', { type: 'image/png' })
  fireEvent.change(input, { target: { files: [file] } })
  await waitFor(() => expect(saveLogo).toHaveBeenCalledWith('clair', file))
  expect(saveOrganisation).not.toHaveBeenCalled()
})
