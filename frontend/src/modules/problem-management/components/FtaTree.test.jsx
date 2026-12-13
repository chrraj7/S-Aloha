import React, { useState } from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import FtaTree from './FtaTree'

afterEach(cleanup)

function Harness() {
  const [data, setData] = useState({})
  return <FtaTree data={data} onChange={setData} />
}

// M1, review of 2026-10-06: the field was unmounted and recreated on every keystroke,
// typing stopped at the first character. We check that the edited element
// is ALWAYS the same DOM node after typing.
it('typing in a cause does not unmount the field', () => {
  render(<Harness />)
  fireEvent.click(screen.getByText('+ cause'))
  const field = screen.getByPlaceholderText('Cause or intermediate event')
  field.focus()

  fireEvent.change(field, { target: { value: 'D' } })
  fireEvent.change(field, { target: { value: 'Disque plein' } })

  expect(field.isConnected).toBe(true)
  expect(document.activeElement).toBe(field)
  expect(field.value).toBe('Disque plein')
})
