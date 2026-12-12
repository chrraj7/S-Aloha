import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import FilterField from './FilterField'

afterEach(cleanup)

// Audit de design, A21 : un filtre garde son libellé à l'écran, même réglé.
it('pose un libellé visible, lié au champ, et borne sa largeur', () => {
  render(<FilterField label="Pratique" width={180}><select defaultValue="incident"><option value="incident">Incidents</option></select></FilterField>)
  const field = screen.getByLabelText('Pratique')
  expect(field.tagName).toBe('SELECT')
  expect(screen.getByText('Pratique').tagName).toBe('LABEL')
  expect(field.hasAttribute('aria-label')).toBe(false)
  expect(field.closest('.field').classList.contains('sized')).toBe(true)
  expect(field.closest('.field').style.getPropertyValue('--w')).toBe('180px')
})

it('sans largeur, laisse le champ à sa taille', () => {
  render(<FilterField label="Du"><input type="date" /></FilterField>)
  expect(screen.getByLabelText('Du').closest('.field').classList.contains('sized')).toBe(false)
})
