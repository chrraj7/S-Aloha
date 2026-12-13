import React, { useState } from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import Tabs, { useTabs } from './Tabs'

// Finding 90 (2026-11-30 audit): the ARIA "Tabs" pattern — panel tied to its tab, a single
// tab in the tab order, left and right arrows wrapping around, Home and End.
function Demo() {
  const ids = useTabs()
  const [current, setCurrent] = useState('a')
  const tabs = [{ id: 'a', label: 'Applications' }, { id: 'b', label: 'Matériels' }, { id: 'c', label: 'Logiciels' }]
  return <>
    <Tabs ids={ids} tabs={tabs} current={current} onSelect={setCurrent} label="Inventory" />
    <div {...ids.panel(current)}>Content {current}</div>
  </>
}
afterEach(cleanup)

it('ties the chosen tab to its panel and leaves only one tab in the tab order', () => {
  render(<Demo />)
  expect(screen.getByRole('tablist', { name: 'Inventory' })).toBeTruthy()
  const tab = screen.getByRole('tab', { name: 'Applications' })
  const panel = screen.getByRole('tabpanel', { name: 'Applications' })
  expect(tab.getAttribute('aria-controls')).toBe(panel.id)
  expect(screen.getAllByRole('tab').map(t => t.tabIndex)).toEqual([0, -1, -1])
})

it('is browsed with the arrows, wrapping around, and with Home and End', () => {
  render(<Demo />)
  const tab = name => screen.getByRole('tab', { name })
  fireEvent.keyDown(tab('Applications'), { key: 'ArrowRight' })
  expect(tab('Matériels').getAttribute('aria-selected')).toBe('true')
  expect(document.activeElement).toBe(tab('Matériels'))
  expect(screen.getByRole('tabpanel', { name: 'Matériels' }).textContent).toBe('Content b')
  fireEvent.keyDown(tab('Matériels'), { key: 'End' })
  expect(document.activeElement).toBe(tab('Logiciels'))
  fireEvent.keyDown(tab('Logiciels'), { key: 'ArrowRight' })
  expect(document.activeElement).toBe(tab('Applications'))
  fireEvent.keyDown(tab('Applications'), { key: 'ArrowLeft' })
  expect(document.activeElement).toBe(tab('Logiciels'))
  fireEvent.keyDown(tab('Logiciels'), { key: 'Home' })
  expect(tab('Applications').getAttribute('aria-selected')).toBe('true')
})
