import React, { useState } from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import Tabs, { useTabs } from './Tabs'

// Constat 90 (audit du 2026-11-30) : le motif ARIA « Tabs » — panneau relié à son onglet, un seul
// onglet dans l'ordre de tabulation, flèches gauche et droite en boucle, Début et Fin.
function Demo() {
  const ids = useTabs()
  const [current, setCurrent] = useState('a')
  const tabs = [{ id: 'a', label: 'Applications' }, { id: 'b', label: 'Matériels' }, { id: 'c', label: 'Logiciels' }]
  return <>
    <Tabs ids={ids} tabs={tabs} current={current} onSelect={setCurrent} label="Inventaire" />
    <div {...ids.panel(current)}>Contenu {current}</div>
  </>
}
afterEach(cleanup)

it('relie l’onglet choisi à son panneau et ne laisse qu’un onglet dans l’ordre de tabulation', () => {
  render(<Demo />)
  expect(screen.getByRole('tablist', { name: 'Inventaire' })).toBeTruthy()
  const tab = screen.getByRole('tab', { name: 'Applications' })
  const panel = screen.getByRole('tabpanel', { name: 'Applications' })
  expect(tab.getAttribute('aria-controls')).toBe(panel.id)
  expect(screen.getAllByRole('tab').map(t => t.tabIndex)).toEqual([0, -1, -1])
})

it('se parcourt aux flèches, en boucle, et par Début et Fin', () => {
  render(<Demo />)
  const tab = name => screen.getByRole('tab', { name })
  fireEvent.keyDown(tab('Applications'), { key: 'ArrowRight' })
  expect(tab('Matériels').getAttribute('aria-selected')).toBe('true')
  expect(document.activeElement).toBe(tab('Matériels'))
  expect(screen.getByRole('tabpanel', { name: 'Matériels' }).textContent).toBe('Contenu b')
  fireEvent.keyDown(tab('Matériels'), { key: 'End' })
  expect(document.activeElement).toBe(tab('Logiciels'))
  fireEvent.keyDown(tab('Logiciels'), { key: 'ArrowRight' })
  expect(document.activeElement).toBe(tab('Applications'))
  fireEvent.keyDown(tab('Applications'), { key: 'ArrowLeft' })
  expect(document.activeElement).toBe(tab('Logiciels'))
  fireEvent.keyDown(tab('Logiciels'), { key: 'Home' })
  expect(tab('Applications').getAttribute('aria-selected')).toBe('true')
})
