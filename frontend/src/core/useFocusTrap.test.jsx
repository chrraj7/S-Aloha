import React, { useRef } from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import useFocusTrap from './useFocusTrap'
import { ConfirmDialog } from './components/ConfirmDialog'
import { setOrganisation, setPageTitle } from './organisation'

afterEach(() => { cleanup(); setPageTitle(''); setOrganisation(null) })

function Box() {
  const ref = useRef(null)
  useFocusTrap(ref)
  return <><button>Dehors</button><div ref={ref}><button>Premier</button><input aria-label="Milieu" /><button>Last</button></div></>
}
const tab = (shiftKey = false) => fireEvent.keyDown(document.activeElement, { key: 'Tab', shiftKey })

it('loops Tab and Shift+Tab within the dialog, and brings back there a tab press coming from elsewhere', () => {
  render(<Box />)
  screen.getByText('Last').focus()
  expect(tab()).toBe(false)                       // key held back: the focus is put back by the trap
  expect(document.activeElement.textContent).toBe('Premier')
  expect(tab(true)).toBe(false)
  expect(document.activeElement.textContent).toBe('Last')
  screen.getByLabelText('Milieu').focus()
  expect(tab()).toBe(true)                        // in the middle, the browser does its job
  screen.getByText('Dehors').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Premier')
})

it('keeps the focus in the confirmation dialog', () => {
  render(<><button>Derrière</button><ConfirmDialog title="Revoke ?" confirmLabel="Revoke" onConfirm={() => {}} onCancel={() => {}} /></>)
  expect(document.activeElement.textContent).toBe('Cancel')
  screen.getByText('Revoke').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Cancel')
})

it('names the page in the browser tab, in front of the organisation', () => {
  setPageTitle('  INC-2026-0038 —  VPN injoignable ')
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · S-Aloha')
  setOrganisation({ name: 'Mairie de Papeete', shortName: 'Papeete' })
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · Papeete · S-Aloha')
  setPageTitle('')
  expect(document.title).toBe('Papeete · S-Aloha')
})

function Stack({ top }) {
  const below = useRef(null)
  useFocusTrap(below)
  return <><div ref={below}><button>Dessous 1</button><button>Dessous 2</button></div>{top && <Top />}</>
}
function Top() {
  const ref = useRef(null)
  useFocusTrap(ref)
  return <div ref={ref}><button>Dessus 1</button><button>Dessus 2</button></div>
}

it('two stacked dialogs: only the top one holds the focus, the one below takes over when it closes', () => {
  // The top dialog opens after the one below, as on screen: the last one opened is on top.
  const { rerender } = render(<Stack top={false} />)
  rerender(<Stack top />)
  // From the top dialog, tabbing loops within it: the trap below does not bring it back to itself.
  screen.getByText('Dessus 2').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessus 1')
  screen.getByText('Dessus 1').focus()
  expect(tab()).toBe(true)
  expect(document.activeElement.textContent).toBe('Dessus 1')
  // A tab press coming from the dialog below comes back to the top one.
  screen.getByText('Dessous 1').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessus 1')
  // With the top dialog closed, the one below takes over.
  rerender(<Stack top={false} />)
  screen.getByText('Dessous 2').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessous 1')
})

it('Escape closes only the top dialog', () => {
  const closed = []
  const { rerender } = render(<ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />)
  rerender(<><ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />
    <ConfirmDialog title="Dessus ?" onConfirm={() => {}} onCancel={() => closed.push('dessus')} /></>)
  fireEvent.keyDown(window, { key: 'Escape' })
  expect(closed).toEqual(['dessus'])
  // With the top dialog closed, Escape closes the one below.
  rerender(<ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />)
  fireEvent.keyDown(window, { key: 'Escape' })
  expect(closed).toEqual(['dessus', 'dessous'])
  // An Escape already handled elsewhere (the palette in its field) does not close the dialog.
  const handled = new KeyboardEvent('keydown', { key: 'Escape', cancelable: true, bubbles: true })
  handled.preventDefault()
  window.dispatchEvent(handled)
  expect(closed).toEqual(['dessus', 'dessous'])
})
