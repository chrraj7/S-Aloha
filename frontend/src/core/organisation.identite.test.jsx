import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { documentTitle, getOrganisation, loadOrganisation, logoUrl, setOrganisation } from './organisation'
import { OrganisationLogo, PanelBrand, SupportContact } from './components/OrganisationBrand'
import ErrorBoundary from './components/ErrorBoundary'
import Login from './pages/Login'
import Organisation from './pages/admin/Organisation'

// F16, étape 1b (ADR-0029) : l'identité de l'organisation, en co-marquage avec Tafarina (ORG-02 à ORG-07).

const PAPEETE = {
  timeZone: 'Pacific/Tahiti', name: 'Mairie de Papeete', shortName: 'Papeete', loginMessage: 'Comptes de la mairie seulement.',
  support: { email: 'support@papeete.example', phone: '+689 40 00 00 00', url: 'https://support.papeete.example' },
  logos: { clair: 'a1b2c3d4e5f60718', sombre: null },
}
const settings = {
  timeZone: 'Europe/Paris', defaultWorkingDays: '', defaultOpeningTime: null, defaultClosingTime: null, defaultHolidays: '', digestTime: '07:30',
  localNow: '2026-12-07T15:04:00', problem: null, updatedAt: null, updatedBy: null,
  name: '', shortName: '', loginMessage: '', support: { email: '', phone: '', url: '' }, logos: { clair: null, sombre: null },
}
const read = vi.fn()
const save = vi.fn()
const saveLogo = vi.fn()
const removeLogo = vi.fn()
vi.mock('../api', () => ({
  api: {
    login: vi.fn(),
    organisation: { get: (...a) => read(...a) },
    admin: {
      organisation: () => Promise.resolve(settings), saveOrganisation: (...a) => save(...a),
      saveOrganisationLogo: (...a) => saveLogo(...a), removeOrganisationLogo: (...a) => removeLogo(...a),
    },
  },
  setUser: vi.fn(),
}))

beforeEach(() => setOrganisation({}))
afterEach(() => { cleanup(); vi.clearAllMocks(); setOrganisation({}) })

const Boom = () => { throw new Error('panne') }

it('ORG-02 : sans réglage, rien ne change — « Tafarina », « Gestion des services IT », l’emblème, l’onglet', () => {
  const { container } = render(<PanelBrand org={getOrganisation()} subtitle="Gestion des services IT" />)
  expect(screen.getByText('Tafarina')).toBeTruthy()
  expect(screen.getByText('Gestion des services IT')).toBeTruthy()
  expect(container.querySelector('img')).toBeNull()
  render(<OrganisationLogo org={getOrganisation()} />)
  expect(document.title).toBe('Tafarina')
  render(<MemoryRouter><Login /></MemoryRouter>)
  expect(document.querySelector('.login-org')).toBeNull()
  expect(document.querySelector('.support-contact')).toBeNull()
})

it('ORG-03 : le nom court (à défaut, le nom) dans l’onglet ; le nom de l’organisation en tête du panneau, Tafarina dessous', () => {
  setOrganisation(PAPEETE)
  expect(document.title).toBe('Papeete · Tafarina')
  setOrganisation({ ...PAPEETE, shortName: '' })
  expect(document.title).toBe('Mairie de Papeete · Tafarina')
  expect(documentTitle({ shortName: '' })).toBe('Tafarina')
  render(<PanelBrand org={getOrganisation()} subtitle="Gestion des services IT" />)
  expect(screen.getByText('Mairie de Papeete')).toBeTruthy()
  expect(screen.getByText('Tafarina')).toBeTruthy()
  expect(screen.queryByText('Gestion des services IT')).toBeNull()
})

it('ORG-04, ORG-06 : la page de connexion porte l’organisation, « avec Tafarina », le message et le support, et garde le lien du code source', () => {
  setOrganisation(PAPEETE)
  render(<MemoryRouter><Login /></MemoryRouter>)
  const card = document.querySelector('.login-card')
  expect(within(card).getByText('Mairie de Papeete')).toBeTruthy()
  expect(within(card).getByText('avec Tafarina')).toBeTruthy()
  expect(within(card).getByText('Comptes de la mairie seulement.')).toBeTruthy()
  expect(within(card).getByRole('link', { name: 'support@papeete.example' }).getAttribute('href')).toBe('mailto:support@papeete.example')
  expect(within(card).getByRole('link', { name: '+689 40 00 00 00' }).getAttribute('href')).toBe('tel:+68940000000')
  expect(within(card).getByRole('link', { name: /Code source · AGPLv3/ })).toBeTruthy()
  // Le panneau de marque et ses quatre blocs restent.
  expect(screen.getAllByRole('listitem')).toHaveLength(4)
})

it('ORG-05 : le logo par sa version ; le sombre se replie sur le clair ; sous le thème, la version de chacun', () => {
  expect(logoUrl(PAPEETE, 'sombre')).toBe('/api/organisation/logo?theme=clair&v=a1b2c3d4e5f60718')
  const both = { ...PAPEETE, logos: { clair: 'aaaa', sombre: 'bbbb' } }
  expect(logoUrl(both, 'sombre')).toBe('/api/organisation/logo?theme=sombre&v=bbbb')
  const { container } = render(<OrganisationLogo org={both} background="theme" />)
  const imgs = [...container.querySelectorAll('img')]
  expect(imgs.map(i => i.className)).toEqual(['org-logo for-light', 'org-logo for-dark'])
  expect(imgs.every(i => i.getAttribute('alt') === '')).toBe(true)
})

it('ORG-06 : un lien du support autre que http(s) n’est pas rendu ; une page en erreur donne le contact du support', () => {
  render(<SupportContact org={{ support: { email: '', phone: '', url: 'javascript:alert(1)' } }} />)
  expect(screen.queryByRole('link')).toBeNull()
  cleanup()
  setOrganisation(PAPEETE)
  vi.spyOn(console, 'error').mockImplementation(() => {})
  render(<ErrorBoundary><Boom /></ErrorBoundary>)
  expect(screen.getByRole('link', { name: 'support.papeete.example' }).getAttribute('href')).toBe('https://support.papeete.example')
})

it('ORG-07 : l’identité lue sans connexion avant le premier affichage', async () => {
  read.mockResolvedValueOnce(PAPEETE)
  await loadOrganisation()
  expect(getOrganisation()).toMatchObject({ name: 'Mairie de Papeete', shortName: 'Papeete', logos: { clair: 'a1b2c3d4e5f60718', sombre: null } })
  expect(document.title).toBe('Papeete · Tafarina')
})

it('Administration › Organisation : l’identité s’enregistre seule, les logos se déposent et se retirent, l’aperçu suit la saisie', async () => {
  save.mockResolvedValue(settings)
  read.mockResolvedValue(PAPEETE)
  saveLogo.mockResolvedValue({ clair: 'cafe0123cafe0123', sombre: null })
  removeLogo.mockResolvedValue({ clair: null, sombre: null })
  render(<Organisation />)
  const name = await screen.findByLabelText('Nom de l’organisation')
  fireEvent.change(name, { target: { value: 'Mairie de Papeete' } })
  // L'aperçu suit la saisie : panneau, connexion claire et sombre.
  expect(screen.getAllByText('Mairie de Papeete')).toHaveLength(3)
  fireEvent.change(screen.getByLabelText('Courriel'), { target: { value: 'support@papeete.example' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(save).toHaveBeenCalled())
  const dto = save.mock.calls[0][0]
  expect(dto).toMatchObject({ name: 'Mairie de Papeete', supportEmail: 'support@papeete.example', shortName: '' })
  expect(dto).not.toHaveProperty('timeZone')
  expect(await screen.findByText('Réglages enregistrés : identité.')).toBeTruthy()

  const file = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'logo.png', { type: 'image/png' })
  fireEvent.change(screen.getByLabelText('Logo pour fond clair'), { target: { files: [file] } })
  await waitFor(() => expect(saveLogo).toHaveBeenCalledWith('clair', file))
  const retirer = await screen.findByRole('button', { name: 'Retirer le logo clair' })
  expect(document.querySelector('img[src="/api/organisation/logo?theme=clair&v=cafe0123cafe0123"]')).toBeTruthy()
  // #1078 : le retrait d'un logo se confirme, le logo nommé ; « Annuler » ne retire rien.
  fireEvent.click(retirer)
  let box = await screen.findByRole('alertdialog', { name: 'Retirer le logo clair ?' })
  fireEvent.click(within(box).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(removeLogo).not.toHaveBeenCalled()
  fireEvent.click(retirer)
  box = await screen.findByRole('alertdialog', { name: 'Retirer le logo clair ?' })
  const ok = within(box).getByRole('button', { name: 'Retirer' })
  expect(ok.classList.contains('danger')).toBe(true)
  fireEvent.click(ok)
  await waitFor(() => expect(removeLogo).toHaveBeenCalledWith('clair'))
  await waitFor(() => expect(screen.queryByRole('button', { name: 'Retirer le logo clair' })).toBeNull())
})
