import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import FileButton from './FileButton'

afterEach(cleanup)

// Design audit, A50: a file is chosen through a real button; the native field stays hidden.
it('opens the hidden file field through a button and returns the chosen file', () => {
  const onFile = vi.fn()
  render(<FileButton label="Choose a file" inputLabel="CSV file" accept=".csv" onFile={onFile} />)
  const input = screen.getByLabelText('CSV file')
  expect(input.hidden).toBe(true)
  expect(input.tabIndex).toBe(-1)
  const click = vi.spyOn(input, 'click')
  fireEvent.click(screen.getByRole('button', { name: 'Choose a file' }))
  expect(click).toHaveBeenCalled()
  const file = new File(['a;b'], 'ci.csv', { type: 'text/csv' })
  fireEvent.change(input, { target: { files: [file] } })
  expect(onFile).toHaveBeenCalledWith(file)
})

it('disabled or busy, the button does not trigger', () => {
  render(<FileButton label="Importer" busy onFile={() => {}} />)
  const button = screen.getByRole('button', { name: 'Importer' })
  expect(button.disabled).toBe(true)
  expect(button.getAttribute('aria-busy')).toBe('true')
})
