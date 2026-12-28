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
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · Tafarina')
  setOrganisation({ name: 'Mairie de Papeete', shortName: 'Papeete' })
  expect(document.title).toBe('INC-2026-0038 — VPN injoignable · Papeete · Tafarina')
  setPageTitle('')
  expect(document.title).toBe('Papeete · Tafarina')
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

it('deux boîtes empilées : seule celle du dessus tient le focus, celle du dessous reprend à sa fermeture', () => {
  // La boîte du dessus s'ouvre après celle du dessous, comme à l'écran : la dernière ouverte est au-dessus.
  const { rerender } = render(<Stack top={false} />)
  rerender(<Stack top />)
  // Depuis la boîte du dessus, la tabulation tourne dans celle-ci : le piège du dessous ne la ramène pas chez lui.
  screen.getByText('Dessus 2').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessus 1')
  screen.getByText('Dessus 1').focus()
  expect(tab()).toBe(true)
  expect(document.activeElement.textContent).toBe('Dessus 1')
  // Une tabulation partie de la boîte du dessous revient à celle du dessus.
  screen.getByText('Dessous 1').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessus 1')
  // La boîte du dessus fermée, celle du dessous reprend la main.
  rerender(<Stack top={false} />)
  screen.getByText('Dessous 2').focus()
  tab()
  expect(document.activeElement.textContent).toBe('Dessous 1')
})

it('Échap ne ferme que la boîte du dessus', () => {
  const closed = []
  const { rerender } = render(<ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />)
  rerender(<><ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />
    <ConfirmDialog title="Dessus ?" onConfirm={() => {}} onCancel={() => closed.push('dessus')} /></>)
  fireEvent.keyDown(window, { key: 'Escape' })
  expect(closed).toEqual(['dessus'])
  // La boîte du dessus fermée, Échap ferme celle du dessous.
  rerender(<ConfirmDialog title="Dessous ?" onConfirm={() => {}} onCancel={() => closed.push('dessous')} />)
  fireEvent.keyDown(window, { key: 'Escape' })
  expect(closed).toEqual(['dessus', 'dessous'])
  // Un Échap déjà traité ailleurs (la palette dans son champ) ne ferme pas la boîte.
  const handled = new KeyboardEvent('keydown', { key: 'Escape', cancelable: true, bubbles: true })
  handled.preventDefault()
  window.dispatchEvent(handled)
  expect(closed).toEqual(['dessus', 'dessous'])
})
