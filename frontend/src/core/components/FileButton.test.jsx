import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import FileButton from './FileButton'

afterEach(cleanup)

// Audit de design, A50 : un fichier se choisit par un vrai bouton ; le champ natif reste caché.
it('ouvre le champ fichier caché par un bouton et rend le fichier choisi', () => {
  const onFile = vi.fn()
  render(<FileButton label="Choisir un fichier" inputLabel="Fichier CSV" accept=".csv" onFile={onFile} />)
  const input = screen.getByLabelText('Fichier CSV')
  expect(input.hidden).toBe(true)
  expect(input.tabIndex).toBe(-1)
  const click = vi.spyOn(input, 'click')
  fireEvent.click(screen.getByRole('button', { name: 'Choisir un fichier' }))
  expect(click).toHaveBeenCalled()
  const file = new File(['a;b'], 'ci.csv', { type: 'text/csv' })
  fireEvent.change(input, { target: { files: [file] } })
  expect(onFile).toHaveBeenCalledWith(file)
})

it('désactivé ou occupé, le bouton ne s’actionne pas', () => {
  render(<FileButton label="Importer" busy onFile={() => {}} />)
  const button = screen.getByRole('button', { name: 'Importer' })
  expect(button.disabled).toBe(true)
  expect(button.getAttribute('aria-busy')).toBe('true')
})
