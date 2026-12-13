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

// ORG-11 to ORG-16 (ADR-0029), step 1a-2: the interface in the organisation's time, with the workstation elsewhere.
// The workstation is simulated by its offset (`getTimezoneOffset`), the organisation by its IANA name; the time zones
// tested are west (Pacific/Tahiti, UTC−10) and east (Pacific/Noumea, UTC+11) of Greenwich.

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

/** The workstation at UTC+3 (Antananarivo), without summer time. */
const posteAt = minutes => vi.spyOn(Date.prototype, 'getTimezoneOffset').mockReturnValue(-minutes)

beforeEach(() => setOrganisationTimeZone(null))
afterEach(() => { cleanup(); vi.restoreAllMocks(); vi.useRealTimers(); setOrganisationTimeZone(null) })

it("ORG-13: a time shows in the organisation's time zone, the offset follows when the workstation is elsewhere", () => {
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

it("ORG-13: no offset when the workstation is on the organisation's time", () => {
  setOrganisationTimeZone('Europe/Paris')
  posteAt(60)
  expect(dateTimeFr('2026-01-15T08:12:00Z')).toBe('15/01/2026 09:12')
})

it("ORG-11: a calendar date is never converted, an instant gives the organisation's day", () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(calendarFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(calendarFr('2026-12-07')).toBe('07/12/2026')
  expect(dateFr('2026-12-07T00:00:00Z')).toBe('06/12/2026')
  setOrganisationTimeZone('Pacific/Noumea')
  expect(calendarFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(dateFr('2026-12-07T20:00:00Z')).toBe('08/12/2026')
  // Due date of a request: an entered day (midnight UTC) or a computed instant (template's target time).
  expect(dueDateFr('2026-12-07T00:00:00Z')).toBe('07/12/2026')
  expect(dueDateFr('2026-12-07T20:00:00Z')).toBe('08/12/2026')
  expect(calendarFr(null)).toBe('—')
})

it('ORG-11: a record shows a calendar date as entered, and sends it back at midnight UTC', () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  const fd = { key: 'dueDate', label: 'Due date', type: 'date' }
  expect(display(fd, { dueDate: '2026-12-07T00:00:00Z' })).toBe('07/12/2026')
  expect(toForm([fd], { dueDate: '2026-12-07T00:00:00Z' }).dueDate).toBe('2026-12-07')
  expect(toPayload([fd], { dueDate: '2026-12-07' }).dueDate).toBe('2026-12-07T00:00:00.000Z')
})

it('ORG-12: "today" is the organisation\'s day, to the west as to the east', () => {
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

it('ORG-14: a "date and time" field is read in the organisation\'s time, whatever the workstation', () => {
  posteAt(180)
  setOrganisationTimeZone('Pacific/Tahiti')
  expect(fromZonedInput('2026-12-07T09:12')).toBe('2026-12-07T19:12:00.000Z')
  expect(toZonedInput('2026-12-07T19:12:00Z')).toBe('2026-12-07T09:12')
  setOrganisationTimeZone('Pacific/Noumea')
  expect(fromZonedInput('2026-12-07T09:12')).toBe('2026-12-06T22:12:00.000Z')
  setOrganisationTimeZone('Europe/Paris')
  expect(fromZonedInput('2026-07-07T09:12')).toBe('2026-07-07T07:12:00.000Z')
  // The hour skipped by the switch to summer time (02:30 does not exist on 29 March) moves one hour later.
  expect(fromZonedInput('2026-03-29T02:30')).toBe('2026-03-29T01:30:00.000Z')
  expect(fromZonedInput('')).toBeNull()
})

it('ORG-14: the form states the time zone next to the field and sends the instant in UTC', () => {
  setOrganisationTimeZone('Pacific/Tahiti')
  const fields = [{ key: 'plannedStart', label: 'Planned start', type: 'datetime' }]
  const form = toForm(fields, { plannedStart: '2026-12-07T19:12:00Z' })
  expect(form.plannedStart).toBe('2026-12-07T09:12')
  render(<RecordForm fields={fields} form={form} onChange={() => {}} />)
  const input = screen.getByLabelText('Planned start')
  expect(screen.getByText('Time in Tahiti').id).toBe(input.getAttribute('aria-describedby'))
  expect(toPayload(fields, { plannedStart: '2026-12-07T09:12' }).plannedStart).toBe('2026-12-07T19:12:00.000Z')
  expect(zoneLabel()).toBe('time in Tahiti')
  setOrganisationTimeZone('Indian/Antananarivo')
  expect(zoneLabel()).toBe('time in Antananarivo')
})

it("ORG-13: a CSV export gives the times in the organisation's time zone and names it in the header", () => {
  setOrganisationTimeZone('Europe/Paris')
  posteAt(180)
  expect(zoned('Start')).toBe('Start (Europe/Paris)')
  expect(dateTime('2026-01-15T08:12:00Z')).toBe('15/01/2026 09:12')
  expect(dateTime(null)).toBe('')
})

it("ORG-07: the time zone is read without sign-in before the first display; an unknown name leaves the workstation's", async () => {
  read.mockResolvedValueOnce({ timeZone: 'Pacific/Noumea' })
  await loadOrganisation()
  expect(organisationTimeZone()).toBe('Pacific/Noumea')
  setOrganisationTimeZone('Mars/Olympus')
  expect(organisationTimeZone()).toBe(new Intl.DateTimeFormat().resolvedOptions().timeZone)
  // Without an answer from the API, the application still shows, in the workstation's time.
  read.mockReturnValueOnce(new Promise(() => {}))
  await loadOrganisation({ timeout: 5 })
  expect(organisationTimeZone()).toBe(new Intl.DateTimeFormat().resolvedOptions().timeZone)
})

it('Administration › Organisation: the time zone, the default calendar and the summary time, applied as soon as saved', async () => {
  save.mockImplementation(dto => Promise.resolve({ ...settings, ...dto, localNow: '2026-12-07T04:04:00', updatedAt: '2026-12-07T14:04:00Z', updatedBy: 'Admin' }))
  // After saving, the application reads the organisation again (without sign-in): the new time zone.
  read.mockResolvedValue({ timeZone: 'Pacific/Tahiti' })
  render(<Organisation />)
  expect(await screen.findByText('07/12/2026 15:04')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Time zone'), { target: { value: 'Pacific/Tahiti' } })
  fireEvent.click(screen.getByLabelText('Saturday'))
  fireEvent.change(screen.getByLabelText('Email daily digest'), { target: { value: '06:45' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(save).toHaveBeenCalled())
  expect(save.mock.calls[0][0]).toMatchObject({ timeZone: 'Pacific/Tahiti', defaultWorkingDays: '1,2,3,4,5,6', digestTime: '06:45',
    defaultOpeningTime: '08:00', defaultHolidays: '2026-12-25' })
  expect(await screen.findByText('Settings saved: time.')).toBeTruthy()
  expect(organisationTimeZone()).toBe('Pacific/Tahiti')
})

it("ORG-16: the organisation's calendar prefills a new service, without overwriting a received value", async () => {
  calendar.mockResolvedValueOnce({ timeZone: 'Europe/Paris', workingDays: '1,2,3,4,5', openingTime: '08:00', closingTime: '18:00', holidays: '' })
  const config = {
    title: 'Service catalogue', sub: '', statuses: [], columns: [], basePath: '/services', empty: 'Aucun service.',
    createLabel: '+ New service', createTitle: 'New service',
    fields: [{ key: 'title', label: 'Service', required: true }, { key: 'workingDays', label: 'Working days' },
      { key: 'openingTime', label: 'Opening', type: 'time' }, { key: 'closingTime', label: 'Closing', type: 'time' }],
    api: { list: () => Promise.resolve([]), create: vi.fn() },
    createDefaults: () => calendar().then(c => ({ workingDays: c.workingDays, openingTime: c.openingTime, closingTime: c.closingTime })),
  }
  render(<MemoryRouter initialEntries={['/services?new=1&closingTime=17:00']}><RecordList config={config} /></MemoryRouter>)
  await waitFor(() => expect(screen.getByLabelText('Working days').value).toBe('1,2,3,4,5'))
  expect(screen.getByLabelText('Opening').value).toBe('08:00')
  expect(screen.getByLabelText('Closing').value).toBe('17:00')
})
