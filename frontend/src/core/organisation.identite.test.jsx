import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { documentTitle, getOrganisation, loadOrganisation, logoUrl, setOrganisation } from './organisation'
import { OrganisationLogo, PanelBrand, SupportContact } from './components/OrganisationBrand'
import ErrorBoundary from './components/ErrorBoundary'
import Login from './pages/Login'
import Organisation from './pages/admin/Organisation'

// F16, step 1b (ADR-0029): the organisation's identity, co-branded with S-Aloha (ORG-02 to ORG-07).

const PAPEETE = {
  timeZone: 'Pacific/Tahiti', name: 'Mairie de Papeete', shortName: 'Papeete', loginMessage: 'Accounts de la mairie seulement.',
  support: { email: 'support@papeete.example', phone: '+689 40 00 00 00', url: 'https://support.papeete.example' },
  logos: { light: 'a1b2c3d4e5f60718', dark: null },
}
const settings = {
  timeZone: 'Europe/Paris', defaultWorkingDays: '', defaultOpeningTime: null, defaultClosingTime: null, defaultHolidays: '', digestTime: '07:30',
  localNow: '2026-12-07T15:04:00', problem: null, updatedAt: null, updatedBy: null,
  name: '', shortName: '', loginMessage: '', support: { email: '', phone: '', url: '' }, logos: { light: null, dark: null },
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

it('ORG-02: without settings, nothing changes — "S-Aloha", "IT service management", the emblem, the tab', () => {
  const { container } = render(<PanelBrand org={getOrganisation()} subtitle="IT service management" />)
  expect(screen.getByText('S-Aloha')).toBeTruthy()
  expect(screen.getByText('IT service management')).toBeTruthy()
  expect(container.querySelector('img')).toBeNull()
  render(<OrganisationLogo org={getOrganisation()} />)
  expect(document.title).toBe('S-Aloha')
  render(<MemoryRouter><Login /></MemoryRouter>)
  expect(document.querySelector('.login-org')).toBeNull()
  expect(document.querySelector('.support-contact')).toBeNull()
})

it("ORG-03: the short name (failing that, the name) in the tab; the organisation's name at the top of the panel, S-Aloha below", () => {
  setOrganisation(PAPEETE)
  expect(document.title).toBe('Papeete · S-Aloha')
  setOrganisation({ ...PAPEETE, shortName: '' })
  expect(document.title).toBe('Mairie de Papeete · S-Aloha')
  expect(documentTitle({ shortName: '' })).toBe('S-Aloha')
  render(<PanelBrand org={getOrganisation()} subtitle="IT service management" />)
  expect(screen.getByText('Mairie de Papeete')).toBeTruthy()
  expect(screen.getByText('S-Aloha')).toBeTruthy()
  expect(screen.queryByText('IT service management')).toBeNull()
})

it('ORG-04, ORG-06: the sign-in page carries the organisation, "with S-Aloha", the message and the support, and keeps the source code link', () => {
  setOrganisation(PAPEETE)
  render(<MemoryRouter><Login /></MemoryRouter>)
  const card = document.querySelector('.login-card')
  expect(within(card).getByText('Mairie de Papeete')).toBeTruthy()
  expect(within(card).getByText('with S-Aloha')).toBeTruthy()
  expect(within(card).getByText('Accounts de la mairie seulement.')).toBeTruthy()
  expect(within(card).getByRole('link', { name: 'support@papeete.example' }).getAttribute('href')).toBe('mailto:support@papeete.example')
  expect(within(card).getByRole('link', { name: '+689 40 00 00 00' }).getAttribute('href')).toBe('tel:+68940000000')
  expect(within(card).getByRole('link', { name: /Source code · AGPLv3/ })).toBeTruthy()
  // The brand panel and its four blocks stay.
  expect(screen.getAllByRole('listitem')).toHaveLength(4)
})

it("ORG-05: the logo by its version; the dark one falls back on the light one; under the theme, each one's version", () => {
  expect(logoUrl(PAPEETE, 'dark')).toBe('/api/organisation/logo?theme=light&v=a1b2c3d4e5f60718')
  const both = { ...PAPEETE, logos: { light: 'aaaa', dark: 'bbbb' } }
  expect(logoUrl(both, 'dark')).toBe('/api/organisation/logo?theme=dark&v=bbbb')
  const { container } = render(<OrganisationLogo org={both} background="theme" />)
  const imgs = [...container.querySelectorAll('img')]
  expect(imgs.map(i => i.className)).toEqual(['org-logo for-light', 'org-logo for-dark'])
  expect(imgs.every(i => i.getAttribute('alt') === '')).toBe(true)
})

it('ORG-06: a support link other than http(s) is not rendered; a page in error gives the support contact', () => {
  render(<SupportContact org={{ support: { email: '', phone: '', url: 'javascript:alert(1)' } }} />)
  expect(screen.queryByRole('link')).toBeNull()
  cleanup()
  setOrganisation(PAPEETE)
  vi.spyOn(console, 'error').mockImplementation(() => {})
  render(<ErrorBoundary><Boom /></ErrorBoundary>)
  expect(screen.getByRole('link', { name: 'support.papeete.example' }).getAttribute('href')).toBe('https://support.papeete.example')
})

it('ORG-07: the identity read without sign-in before the first display', async () => {
  read.mockResolvedValueOnce(PAPEETE)
  await loadOrganisation()
  expect(getOrganisation()).toMatchObject({ name: 'Mairie de Papeete', shortName: 'Papeete', logos: { light: 'a1b2c3d4e5f60718', dark: null } })
  expect(document.title).toBe('Papeete · S-Aloha')
})

it('Administration › Organisation: the identity is saved alone, the logos are uploaded and removed, the preview follows the input', async () => {
  save.mockResolvedValue(settings)
  read.mockResolvedValue(PAPEETE)
  saveLogo.mockResolvedValue({ light: 'cafe0123cafe0123', dark: null })
  removeLogo.mockResolvedValue({ light: null, dark: null })
  render(<Organisation />)
  const name = await screen.findByLabelText('Organisation name')
  fireEvent.change(name, { target: { value: 'Mairie de Papeete' } })
  // The preview follows the input: panel, light and dark sign-in.
  expect(screen.getAllByText('Mairie de Papeete')).toHaveLength(3)
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'support@papeete.example' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(save).toHaveBeenCalled())
  const dto = save.mock.calls[0][0]
  expect(dto).toMatchObject({ name: 'Mairie de Papeete', supportEmail: 'support@papeete.example', shortName: '' })
  expect(dto).not.toHaveProperty('timeZone')
  expect(await screen.findByText('Settings saved: identity.')).toBeTruthy()

  const file = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'logo.png', { type: 'image/png' })
  fireEvent.change(screen.getByLabelText('Logo for a light background'), { target: { files: [file] } })
  await waitFor(() => expect(saveLogo).toHaveBeenCalledWith('light', file))
  const retirer = await screen.findByRole('button', { name: 'Remove the logo light' })
  expect(document.querySelector('img[src="/api/organisation/logo?theme=light&v=cafe0123cafe0123"]')).toBeTruthy()
  fireEvent.click(retirer)
  await waitFor(() => expect(removeLogo).toHaveBeenCalledWith('light'))
  await waitFor(() => expect(screen.queryByRole('button', { name: 'Remove the logo light' })).toBeNull())
})
