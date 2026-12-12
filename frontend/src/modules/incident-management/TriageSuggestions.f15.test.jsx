import React, { useState } from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import TriageSuggestions from './TriageSuggestions'
import { incidentConfig } from './config'
import { resetFeatures } from '../../core/features'

// Chantier F15, étape 3c (constat 51) : à la déclaration, rattacher à un incident ouvert proche
// plutôt que créer un doublon ; l'incident créé est rattaché à son parent (INC-16).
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

it('constat 51 : « C’est la même panne » retient le parent, et se défait ; l’encadré est annoncé', async () => {
  answer = { suggestions: [], related: [{ id: 21, reference: 'INC-2026-0021', title: 'Le VPN ne répond plus', status: 'In progress' }] }
  render(<Form />)
  const attach = await screen.findByRole('button', { name: 'C\'est la même panne : rattacher à INC-2026-0021' })
  expect(screen.getByLabelText('Suggestions du tri assisté').getAttribute('aria-live')).toBe('polite')
  expect(attach.getAttribute('aria-pressed')).toBe('false')
  fireEvent.click(attach)
  expect(screen.getByLabelText('Parent').textContent).toBe('INC-2026-0021')
  const undo = screen.getByRole('button', { name: 'Ne plus rattacher' })
  expect(undo.getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(undo)
  expect(screen.getByLabelText('Parent').textContent).toBe('')
})

it('constat 51, INC-16 : l’incident créé est rattaché au parent choisi, et à rien sinon', async () => {
  await incidentConfig.afterCreate({ id: 42 }, { _parent: 'INC-2026-0021' })
  expect(setParent).toHaveBeenCalledWith(42, 'INC-2026-0021')
  setParent.mockClear()
  expect(incidentConfig.afterCreate({ id: 43 }, {})).toBeNull()
  expect(setParent).not.toHaveBeenCalled()
})
