import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import EmptyState from './EmptyState'

afterEach(cleanup)

// Audit de design, A16 : un état vide dit ce qui manque, l'explique et mène quelque part.
it('montre le titre, l’explication et l’action, dans une carte', () => {
  const { container } = render(<EmptyState title="No scan job" action={<button className="btn">Create a first job</button>}>
    Commencez par un balayage IP.</EmptyState>)
  expect(screen.getByRole('heading', { name: 'No scan job' })).toBeTruthy()
  expect(screen.getByText('Commencez par un balayage IP.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Create a first job' })).toBeTruthy()
  expect(container.firstChild.className).toBe('card empty-state')
})

it('sans explication ni action, ne rend que le titre ; `plain` ôte le cadre', () => {
  const { container } = render(<EmptyState plain title="No probable duplicate" />)
  expect(container.querySelector('p')).toBeNull()
  expect(container.querySelector('.empty-state-actions')).toBeNull()
  expect(container.firstChild.className).toBe('empty-state plain')
})
