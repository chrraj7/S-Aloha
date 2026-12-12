import React from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import {
  calendarFr, dateFr, dateTimeFr, dayOf, dueDateFr, fromZonedInput, organisationTimeZone, setOrganisationTimeZone, shiftDay,
  startOfDay, timeFr, toZonedInput, todayIso, zoneLabel,
} from './fields'
import { dateTime, zoned } from './pages/reporting/exportCsv'
import { periodBounds } from './pages/Reporting'
import { loadOrganisation } from './organisation'
import RecordForm, { toForm, toPayload } from './components/RecordForm'
import { display } from './components/RecordBlocks'
import RecordList from './components/RecordList'
import Organisation from './pages/admin/Organisation'

// ORG-11 à ORG-16 (ADR-0029), étape 1a-2 : l'interface à l'heure de l'organisation, le poste étant ailleurs.
// Le poste est simulé par son décalage (`getTimezoneOffset`), l'organisation par son nom IANA ; les fuseaux
// testés sont à l'ouest (Pacific/Tahiti, UTC−10) et à l'est (Pacific/Noumea, UTC+11) de Greenwich.

const settings = {
  timeZone: 'Europe/Paris', defaultWorkingDays: '1,2,3,4,5', defaultOpeningTime: '08:00', defaultClosingTime: '18:00',
  defaultHolidays: '2026-12-25', digestTime: '07:30', localNow: '2026-12-07T15:04:12.5', problem: null, updatedAt: null, updatedBy: null,
}
const read = vi.fn()
const save = vi.fn()
const calendar = vi.fn()
vi.mock('../api', () => ({
  api: {
    organisation: { get: (...a) => read(...a), calendar: (...a) => calendar(...a) },
    admin: { organisation: () => Promise.resolve(settings), saveOrganisation: (...a) => save(...a) },
  },
  getUser: () => ({ username: 'admin', displayName: 'Admin', role: 'Admin' }),
}))

/** Le poste à UTC+3 (Antananarivo), sans heure d'été. */
const posteAt = minutes => vi.spyOn(Date.prototype, 'getTimezoneOffset').mockReturnValue(-minutes)

beforeEach(() => setOrganisationTimeZone(null))
afterEach(() => { cleanup(); vi.restoreAllMocks(); vi.useRealTimers(); setOrganisationTimeZone(null) })

it('ORG-13 : une heure s’affiche dans le fuseau de l’organisation, le décalage suit quand le poste est ailleurs', () => {
  setOrganisationTimeZone('Europe/Paris')
  posteAt(180)   // Indian/Antananarivo
  expect(dateTimeFr('2026-01-15T08:12:00Z')).toBe('15/01/2026 09:12 UTC+1')
  expect(timeFr('2026-01-15T08:12:00Z')).toBe('09:12 UTC+1')
  expect(dateTimeFr('2026-07-15T08:12:00Z')).toBe('15/07/2026 10:12 UTC+2')
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(dateTimeFr('2026-12-07T00:30:00Z')).toBe('06/12/2026 14:30 UTC−10')
  setOrganisationTimeZone('Asia/Kolkata')
  expect(timeFr('2026-12-07T00:00:00Z')).toBe('05:30 UTC+5:30')
})

it('ORG-13 : pas de décalage quand le poste est à l’heure de l’organisation', () => {
  setOrganisationTimeZone('Europe/Paris')
  posteAt(60)
  expect(dateTimeFr('2026-01-15T08:12:00Z')).toBe('15/01/2026 09:12')
})

it('ORG-11 : une date du calendrier n’est jamais convertie, un instant donne le jour de l’organisation', () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(calendarFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(calendarFr('2026-12-07')).toBe('07/12/2026')
  expect(dateFr('2026-12-07T00:00:00Z')).toBe('06/12/2026')
  setOrganisationTimeZone('Pacific/Noumea')
  expect(calendarFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(dateFr('2026-12-07T20:00:00Z')).toBe('08/12/2026')
  // Échéance d'une demande : un jour saisi (minuit UTC) ou un instant calculé (délai du modèle).
  expect(dueDateFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(dueDateFr('2026-12-07T20:00:00Z')).toBe('08/12/2026')
  expect(calendarFr(null)).toBe('—')
})

it('ORG-11 : une fiche affiche une date du calendrier telle que saisie, et la renvoie à minuit UTC', () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  const fd = { key: 'dueDate', label: 'Échéance', type: 'date' }
  expect(display(fd, { dueDate: '2026-12-07T00:00:00Z' })).toBe('07/12/2026')
  expect(toForm([fd], { dueDate: '2026-12-07T00:00:00Z' }).dueDate).toBe('2026-12-07')
  expect(toPayload([fd], { dueDate: '2026-12-07' }).dueDate).toBe('2026-12-07T00:00:00.000Z')
})

it('ORG-12 : « aujourd’hui » est le jour de l’organisation, à l’ouest comme à l’est', () => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date('2026-12-08T09:00:00Z'))
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(todayIso()).toBe('2026-12-07')
  expect(periodBounds('7', null, null)).toEqual({ from: '2026-12-01', to: '2026-12-07' })
  setOrganisationTimeZone('Pacific/Noumea')
  expect(todayIso()).toBe('2026-12-08')
  expect(dayOf('2026-12-07T13:00:00Z')).toBe('2026-12-08')
  expect(startOfDay('2026-12-08').toISOString()).toBe('2026-12-07T13:00:00.000Z')
  expect(shiftDay('2026-12-31', 1)).toBe('2027-01-01')
})

it('ORG-14 : un champ « date et heure » se lit à l’heure de l’organisation, quel que soit le poste', () => {
  posteAt(180)
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(fromZonedInput('2026-12-07T09:12')).toBe('2026-12-07T19:12:00.000Z')
  expect(toZonedInput('2026-12-07T19:12:00Z')).toBe('2026-12-07T09:12')
  setOrganisationTimeZone('Pacific/Noumea')
  expect(fromZonedInput('2026-12-07T09:12')).toBe('2026-12-06T22:12:00.000Z')
  setOrganisationTimeZone('Europe/Paris')
  expect(fromZonedInput('2026-07-07T09:12')).toBe('2026-07-07T07:12:00.000Z')
  // L'heure sautée du passage à l'heure d'été (02:30 n'existe pas le 29 mars) passe une heure plus tard.
  expect(fromZonedInput('2026-03-29T02:30')).toBe('2026-03-29T01:30:00.000Z')
  expect(fromZonedInput('')).toBeNull()
})

it('ORG-14 : le formulaire dit le fuseau à côté du champ et envoie l’instant en UTC', () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  const fields = [{ key: 'plannedStart', label: 'Début planifié', type: 'datetime' }]
  const form = toForm(fields, { plannedStart: '2026-12-07T19:12:00Z' })
  expect(form.plannedStart).toBe('2026-12-07T09:12')
  render(<RecordForm fields={fields} form={form} onChange={() => {}} />)
  const input = screen.getByLabelText('Début planifié')
  expect(screen.getByText('Heure de Tahiti').id).toBe(input.getAttribute('aria-describedby'))
  expect(toPayload(fields, { plannedStart: '2026-12-07T09:12' }).plannedStart).toBe('2026-12-07T19:12:00.000Z')
  expect(zoneLabel()).toBe('heure de Tahiti')
  setOrganisationTimeZone('Indian/Antananarivo')
  expect(zoneLabel()).toBe('heure d’Antananarivo')
})

it('ORG-13 : un export CSV donne les heures dans le fuseau de l’organisation et le nomme dans l’en-tête', () => {
  setOrganisationTimeZone('Europe/Paris')
  posteAt(180)
  expect(zoned('Début')).toBe('Début (Europe/Paris)')
  expect(dateTime('2026-01-15T08:12:00Z')).toBe('15/01/2026 09:12')
  expect(dateTime(null)).toBe('')
})

it('ORG-07 : le fuseau est lu sans connexion avant le premier affichage ; un nom inconnu laisse celui du poste', async () => {
  read.mockResolvedValueOnce({ timeZone: 'Pacific/Noumea' })
  await loadOrganisation()
  expect(organisationTimeZone()).toBe('Pacific/Noumea')
  setOrganisationTimeZone('Mars/Olympus')
  expect(organisationTimeZone()).toBe(new Intl.DateTimeFormat().resolvedOptions().timeZone)
  // Sans réponse de l'API, l'application s'affiche quand même, à l'heure du poste.
  read.mockReturnValueOnce(new Promise(() => {}))
  await loadOrganisation({ timeout: 5 })
  expect(organisationTimeZone()).toBe(new Intl.DateTimeFormat().resolvedOptions().timeZone)
})

it('Administration › Organisation : le fuseau, le calendrier par défaut et l’heure du résumé, appliqués dès l’enregistrement', async () => {
  save.mockImplementation(dto => Promise.resolve({ ...settings, ...dto, localNow: '2026-12-07T04:04:00', updatedAt: '2026-12-07T14:04:00Z', updatedBy: 'Admin' }))
  // Après l'enregistrement, l'application relit l'organisation (sans connexion) : le nouveau fuseau.
  read.mockResolvedValue({ timeZone: 'Pacific/Tahiti' })
  render(<Organisation />)
  expect(await screen.findByText('07/12/2026 15:04')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Fuseau horaire'), { target: { value: 'Pacific/Tahiti' } })
  fireEvent.click(screen.getByLabelText('Samedi'))
  fireEvent.change(screen.getByLabelText('Résumé quotidien des courriels'), { target: { value: '06:45' } })
  fireEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
  await waitFor(() => expect(save).toHaveBeenCalled())
  expect(save.mock.calls[0][0]).toMatchObject({ timeZone: 'Pacific/Tahiti', defaultWorkingDays: '1,2,3,4,5,6', digestTime: '06:45',
    defaultOpeningTime: '08:00', defaultHolidays: '2026-12-25' })
  expect(await screen.findByText('Réglages enregistrés : heure.')).toBeTruthy()
  expect(organisationTimeZone()).toBe('Pacific/Tahiti')
})

it('ORG-16 : le calendrier de l’organisation préremplit un nouveau service, sans écraser une valeur reçue', async () => {
  calendar.mockResolvedValueOnce({ timeZone: 'Europe/Paris', workingDays: '1,2,3,4,5', openingTime: '08:00', closingTime: '18:00', holidays: '' })
  const config = {
    title: 'Catalogue des services', sub: '', statuses: [], columns: [], basePath: '/services', empty: 'Aucun service.',
    createLabel: '+ Nouveau service', createTitle: 'Nouveau service',
    fields: [{ key: 'title', label: 'Service', required: true }, { key: 'workingDays', label: 'Jours ouvrés' },
      { key: 'openingTime', label: 'Ouverture', type: 'time' }, { key: 'closingTime', label: 'Fermeture', type: 'time' }],
    api: { list: () => Promise.resolve([]), create: vi.fn() },
    createDefaults: () => calendar().then(c => ({ workingDays: c.workingDays, openingTime: c.openingTime, closingTime: c.closingTime })),
  }
  render(<MemoryRouter initialEntries={['/services?nouveau=1&closingTime=17:00']}><RecordList config={config} /></MemoryRouter>)
  await waitFor(() => expect(screen.getByLabelText('Jours ouvrés').value).toBe('1,2,3,4,5'))
  expect(screen.getByLabelText('Ouverture').value).toBe('08:00')
  expect(screen.getByLabelText('Fermeture').value).toBe('17:00')
})
