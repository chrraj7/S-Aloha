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
  return <><button>Dehors</button><div ref={ref}><button>Premier</button><input aria-label="Milieu" /><button>Dernier</button></div></>
}
const tab = (shiftKey = false) => fireEvent.keyDown(document.activeElement, { key: 'Tab', shiftKey })

it('fait tourner Tab et Maj+Tab dans la boîte, et y ramène une tabulation partie d\'ailleurs', () => {
  render(<Box />)
  screen.getByText('Dernier').focus()
  expect(tab()).toBe(false)                       // touche retenue : le focus est replacé par le piège
  expect(document.activeElement.textContent).toBe('Premier')
  expect(tab(true)).toBe(false)
  expect(document.activeElement.textContent).toBe('Dernier')
  screen.getByLabelText('Milieu').focus()
  expect(tab()).toBe(true)                        // au milieu, le navigateur fait son travail
  screen.getByText('Dehors').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Premier')
})

it('garde le focus dans la boîte de confirmation', () => {
  render(<><button>Derrière</button><ConfirmDialog title="Révoquer ?" confirmLabel="Révoquer" onConfirm={() => {}} onCancel={() => {}} /></>)
  expect(document.activeElement.textContent).toBe('Annuler')
  screen.getByText('Révoquer').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Annuler')
})

it('nomme la page dans l\'onglet du navigateur, devant l\'organisation', () => {
  setPageTitle('  INC-2026-0038 —  VPN injoignable ')
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · S-Aloha')
  setOrganisation({ name: 'Mairie de Papeete', shortName: 'Papeete' })
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · Papeete · S-Aloha')
  setPageTitle('')
  expect(document.title).toBe('Papeete · S-Aloha')
})
