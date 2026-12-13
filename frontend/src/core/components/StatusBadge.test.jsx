import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import StatusBadge from './StatusBadge'

afterEach(cleanup)

// English edition: the shared statuses carry their English value, including those of the templates
// (request catalogue, standard changes): "Proposed" and "Switched off".
it('the shared statuses take their tone without the module configuration', () => {
  render(<>
    <StatusBadge status="Proposed" />
    <StatusBadge status="Switched off" />
    <StatusBadge status="In progress" />
  </>)
  expect(screen.getByText('Proposed').className).toBe('badge t-done')
  expect(screen.getByText('Switched off').className).toBe('badge t-closed')
  expect(screen.getByText('In progress').className).toBe('badge t-progress')
})
