import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import FilterField from './FilterField'

afterEach(cleanup)

// Design audit, A21: a filter keeps its label on screen, even when set.
it('sets a visible label, tied to the field, and bounds its width', () => {
  render(<FilterField label="Practice" width={180}><select defaultValue="incident"><option value="incident">Incidents</option></select></FilterField>)
  const field = screen.getByLabelText('Practice')
  expect(field.tagName).toBe('SELECT')
  expect(screen.getByText('Practice').tagName).toBe('LABEL')
  expect(field.hasAttribute('aria-label')).toBe(false)
  expect(field.closest('.field').classList.contains('sized')).toBe(true)
  expect(field.closest('.field').style.getPropertyValue('--w')).toBe('180px')
})

it('without a width, leaves the field at its size', () => {
  render(<FilterField label="Du"><input type="date" /></FilterField>)
  expect(screen.getByLabelText('Du').closest('.field').classList.contains('sized')).toBe(false)
})
