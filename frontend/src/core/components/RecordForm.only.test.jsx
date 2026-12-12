import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import RecordForm from './RecordForm'

vi.mock('../../api', () => ({ getUser: () => ({ role: 'User' }), api: {} }))
afterEach(cleanup)

const fields = [
  { key: 'title', label: 'Title' },
  { key: 'originReference', label: "Originating record", onlyCreate: true },
  { key: 'value', label: 'Value', create: false },
]

describe('Champs selon le formulaire', () => {
  it('à la création : champ de proposition, sans les champs de suite', () => {
    render(<RecordForm fields={fields} form={{ title: '', originReference: '', value: '' }} onChange={() => {}} creating />)
    expect(screen.getByText("Originating record")).toBeTruthy()
    expect(screen.queryByText('Value')).toBeNull()
  })
  it('sur la fiche : sans le champ de proposition', () => {
    render(<RecordForm fields={fields} form={{ title: '', originReference: '', value: '' }} onChange={() => {}} />)
    expect(screen.queryByText("Originating record")).toBeNull()
    expect(screen.getByText('Value')).toBeTruthy()
  })
  it('champ réservé selon les valeurs saisies (CSI-12 : note d\'une amélioration validée)', () => {
    const note = [{ key: 'value', label: 'Value', managerOnly: form => form.status === 'Validated' }]
    const { container, rerender } = render(<RecordForm fields={note} form={{ value: '2', status: 'Proposed' }} onChange={() => {}} />)
    expect(container.querySelector('input').disabled).toBe(false)
    rerender(<RecordForm fields={note} form={{ value: '2', status: 'Validated' }} onChange={() => {}} />)
    expect(container.querySelector('input').disabled).toBe(true)
    rerender(<RecordForm fields={note} form={{ value: '2', status: 'Validated' }} onChange={() => {}} isManager />)
    expect(container.querySelector('input').disabled).toBe(false)
  })
  it('champ heure (SLM-14 : ouverture et fermeture du service)', () => {
    const { container } = render(<RecordForm fields={[{ key: 'openingTime', label: 'Opening', type: 'time' }]}
      form={{ openingTime: '08:00' }} onChange={() => {}} />)
    const input = container.querySelector('input[type="time"]')
    expect(input).toBeTruthy()
    expect(input.value).toBe('08:00')
  })
})
