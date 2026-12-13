import React from 'react'
import { readFileSync, readdirSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import RecordForm from './RecordForm'
import Attachments from './Attachments'
import LinkedItems from './LinkedItems'

// F15 work, step 1a: labels and keyboard (findings 44, 45 and 46 of the page content audit).
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'agent', role: 'Manager' }),
  api: {
    attachments: {
      list: () => Promise.resolve({ enabled: true, maxFileMb: 1, extensions: ['.pdf'], items: [] }),
      upload: () => Promise.resolve({}), remove: () => Promise.resolve(null), contentUrl: (id) => `/api/attachments/${id}/content`,
    },
    links: {
      list: () => Promise.resolve([{ linkId: 3, type: 'problem', id: 12, reference: 'PRB-2026-0012', title: 'Coupures VPN', status: 'Under analysis', hidden: false }]),
    },
    directory: { search: () => Promise.resolve([]) },
  },
}))
afterEach(() => { cleanup(); vi.restoreAllMocks() })

// Vitest runs from frontend/: the interface code is in src/.
const SRC = join(process.cwd(), 'src')
const sources = (dir) => readdirSync(dir).flatMap((n) => {
  const p = join(dir, n)
  if (statSync(p).isDirectory()) return sources(p)
  return /\.jsx$/.test(n) && !/\.test\.jsx$/.test(n) ? [p] : []
})

it('finding 46: no orphan label in the code (<label>Text</label> without htmlFor or a control inside)', () => {
  const orphelins = sources(SRC).flatMap((p) => {
    const lignes = readFileSync(p, 'utf8').split('\n')
    return lignes.flatMap((l, i) => (/<label>[^<]*<\/label>/.test(l) ? [`${relative(SRC, p)}:${i + 1}`] : []))
  })
  expect(orphelins).toEqual([])
})

it('finding 46: each field of the shared form carries its label, its requirement and its help', () => {
  const fields = [
    { key: 'title', label: 'Title', required: true, hint: 'Une phrase courte' },
    { key: 'impact', label: 'Impact', type: 'select', options: ['Low', 'High'] },
    { key: 'isMajor', label: 'Severity', type: 'checkbox', checkboxLabel: 'Major incident' },
    { key: 'ownerId', label: 'Owner', type: 'person', nameKey: 'ownerDisplayName' },
  ]
  const form = { title: '', impact: '', isMajor: false, ownerId: '', ownerDisplayName: '' }
  render(<RecordForm fields={fields} form={form} onChange={() => {}} creating />)
  const titre = screen.getByLabelText('Title *')
  expect(titre.getAttribute('aria-required')).toBe('true')
  expect(document.getElementById(titre.getAttribute('aria-describedby')).textContent).toBe('Une phrase courte')
  expect(screen.getByLabelText('Impact').tagName).toBe('SELECT')
  expect(screen.getByLabelText(/Major incident/).type).toBe('checkbox')
  // The directory field (DirectoryPicker) receives the identifier of the label.
  expect(screen.getByLabelText('Owner').tagName).toBe('INPUT')
})

it('finding 44: "Attach a file" is a button, usable with the keyboard, that opens the picker', async () => {
  const click = vi.spyOn(HTMLInputElement.prototype, 'click').mockImplementation(() => {})
  render(<Attachments type="incident" id={7} />)
  const bouton = await screen.findByRole('button', { name: '+ Attach a file' })
  bouton.focus()
  expect(document.activeElement).toBe(bouton)
  fireEvent.click(bouton)
  expect(click).toHaveBeenCalledTimes(1)
})

it('finding 45: the link field has a label; "×" says what it removes', async () => {
  render(<MemoryRouter><LinkedItems type="incident" id={7} /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Remove the link to PRB-2026-0012' })).toBeTruthy()
  expect(screen.getByLabelText("Reference of the record to link").tagName).toBe('INPUT')
})
