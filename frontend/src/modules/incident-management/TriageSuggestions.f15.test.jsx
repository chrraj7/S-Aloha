import React, { useState } from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import TriageSuggestions from './TriageSuggestions'
import { incidentConfig } from './config'
import { resetFeatures } from '../../core/features'

// F15 work, step 3c (finding 51): when reporting, attach to a close open incident
// rather than create a duplicate; the created incident is attached to its parent (INC-16).
let answer = { suggestions: [], related: [] }
const setParent = vi.fn(() => Promise.resolve())
vi.mock('../../api', () => ({
  api: {
    features: () => Promise.resolve(['assisted-ticket-triage']),
    triage: { suggest: () => Promise.resolve(answer) },
    incidents: { setParent: (...a) => setParent(...a) },
  },
}))
beforeEach(() => resetFeatures())
afterEach(() => { cleanup(); vi.clearAllMocks(); answer = { suggestions: [], related: [] } })

function Form() {
  const [form, setForm] = useState({ title: 'VPN injoignable', description: '', impact: 'Medium' })
  const merge = patch => setForm(f => ({ ...f, ...patch }))
  return <MemoryRouter>
    <output aria-label="Parent">{form._parent ?? ''}</output>
    <TriageSuggestions form={form} merge={merge} delay={0} />
  </MemoryRouter>
}

it('finding 51: "It is the same outage" keeps the parent, and can be undone; the panel is announced', async () => {
  answer = { suggestions: [], related: [{ id: 21, reference: 'INC-2026-0021', title: 'Le VPN ne répond plus', status: 'In progress' }] }
  render(<Form />)
  const attach = await screen.findByRole('button', { name: 'It is the same outage: attach to INC-2026-0021' })
  expect(screen.getByLabelText('Assisted triage suggestions').getAttribute('aria-live')).toBe('polite')
  expect(attach.getAttribute('aria-pressed')).toBe('false')
  fireEvent.click(attach)
  expect(screen.getByLabelText('Parent').textContent).toBe('INC-2026-0021')
  const undo = screen.getByRole('button', { name: 'Stop attaching' })
  expect(undo.getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(undo)
  expect(screen.getByLabelText('Parent').textContent).toBe('')
})

it('finding 51, INC-16: the created incident is attached to the chosen parent, and to nothing otherwise', async () => {
  await incidentConfig.afterCreate({ id: 42 }, { _parent: 'INC-2026-0021' })
  expect(setParent).toHaveBeenCalledWith(42, 'INC-2026-0021')
  setParent.mockClear()
  expect(incidentConfig.afterCreate({ id: 43 }, {})).toBeNull()
  expect(setParent).not.toHaveBeenCalled()
})
