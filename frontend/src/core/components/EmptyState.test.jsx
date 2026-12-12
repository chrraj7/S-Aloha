import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import EmptyState from './EmptyState'

afterEach(cleanup)

// Audit de design, A16 : un état vide dit ce qui manque, l'explique et mène quelque part.
it('montre le titre, l’explication et l’action, dans une carte', () => {
  const { container } = render(<EmptyState title="Aucune tâche de scan" action={<button className="btn">Créer une première tâche</button>}>
    Commencez par un balayage IP.</EmptyState>)
  expect(screen.getByRole('heading', { name: 'Aucune tâche de scan' })).toBeTruthy()
  expect(screen.getByText('Commencez par un balayage IP.')).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Créer une première tâche' })).toBeTruthy()
  expect(container.firstChild.className).toBe('card empty-state')
})

it('sans explication ni action, ne rend que le titre ; `plain` ôte le cadre', () => {
  const { container } = render(<EmptyState plain title="Aucun doublon probable" />)
  expect(container.querySelector('p')).toBeNull()
  expect(container.querySelector('.empty-state-actions')).toBeNull()
  expect(container.firstChild.className).toBe('empty-state plain')
})
