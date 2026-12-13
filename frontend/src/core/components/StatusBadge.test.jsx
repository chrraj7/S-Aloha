import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import StatusBadge from './StatusBadge'

afterEach(cleanup)

// Édition anglaise : les statuts communs portent leur valeur anglaise, y compris ceux des modèles
// (catalogue de demandes, changements standard) : « Proposed » et « Switched off ».
it('les statuts communs prennent leur tonalité sans la configuration du module', () => {
  render(<>
    <StatusBadge status="Proposed" />
    <StatusBadge status="Switched off" />
    <StatusBadge status="In progress" />
  </>)
  expect(screen.getByText('Proposed').className).toBe('badge t-done')
  expect(screen.getByText('Switched off').className).toBe('badge t-closed')
  expect(screen.getByText('In progress').className).toBe('badge t-progress')
})
