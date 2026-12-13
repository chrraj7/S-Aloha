import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import EmptyState from './EmptyState'

afterEach(cleanup)

// Design audit, A16: an empty state says what is missing, explains it and leads somewhere.
it('shows the title, the explanation and the action, in a card', () => {
  const { container } = render(<EmptyState title="No scan job" action={<button className="btn">Create a first job</button>}>
    Commencez par un balayage IP.</EmptyState>)
  expect(screen.getByRole('heading', { name: 'No scan job' })).toBeTruthy()
  expect(screen.getByText('Commencez par un balayage IP.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Create a first job' })).toBeTruthy()
  expect(container.firstChild.className).toBe('card empty-state')
})

it('without explanation or action, renders only the title; `plain` removes the frame', () => {
  const { container } = render(<EmptyState plain title="No probable duplicate" />)
  expect(container.querySelector('p')).toBeNull()
  expect(container.querySelector('.empty-state-actions')).toBeNull()
  expect(container.firstChild.className).toBe('empty-state plain')
})
