import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import DataTable from './DataTable'

afterEach(cleanup)

const rows = [{ id: 1, name: 'Alpha', owner: null, state: 'Active' }, { id: 2, name: 'Bêta', owner: 'Hery', state: '' }]
const columns = [
  { h: 'Nom', v: r => r.name },
  { h: 'Responsable', v: r => r.owner },
  { h: 'État', v: r => r.state, cell: 'status' },
  { h: 'Actions', hidden: true, cell: 'actions', v: r => <button>Ouvrir {r.name}</button> },
]

it('écrit des en-têtes de colonne, une légende, et « — » pour une valeur vide', () => {
  render(<DataTable caption="Éléments" columns={columns} rows={rows} compact />)
  const table = screen.getByRole('table', { name: 'Éléments' })
  expect(table.className).toBe('compact cards')
  expect(table.parentElement.className).toBe('table-wrap')
  const heads = screen.getAllByRole('columnheader')
  expect(heads.map(h => h.getAttribute('scope'))).toEqual(['col', 'col', 'col', 'col'])
  expect(heads[3].querySelector('.sr-only').textContent).toBe('Actions')
  const cells = [...table.querySelectorAll('tbody tr')].map(tr => [...tr.children].map(td => td.textContent))
  expect(cells).toEqual([['Alpha', '—', 'Active', 'Ouvrir Alpha'], ['Bêta', 'Hery', '—', 'Ouvrir Bêta']])
})

it('prépare la carte d’un téléphone : la première colonne est le titre, les autres portent leur nom', () => {
  render(<DataTable columns={columns} rows={rows} />)
  const line = screen.getByText('Alpha').closest('tr')
  expect([...line.children].map(td => [td.dataset.cell, td.dataset.label])).toEqual(
    [['title', undefined], [undefined, 'Responsable'], ['status', undefined], ['actions', undefined]])
})

it('dit la liste vide quand on lui donne la phrase, ignore une colonne absente, se passe de cadre sur demande', () => {
  const { container } = render(<DataTable columns={[...columns, false && { h: 'Secret', v: () => 'x' }]} rows={[]} empty="Aucun élément." wrap={false} cards={false} />)
  expect(screen.getByText('Aucun élément.').getAttribute('colspan')).toBe('4')
  expect(container.firstChild.tagName).toBe('TABLE')
  expect(container.firstChild.className).toBe('')
  expect(screen.queryByText('Secret')).toBeNull()
})

it('pendant le chargement : `aria-busy`, des lignes d’attente, ni ligne ni phrase de liste vide', () => {
  const { container, rerender } = render(<DataTable busy columns={columns} rows={[]} empty="Aucun élément." />)
  expect(container.querySelector('table').getAttribute('aria-busy')).toBe('true')
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(3)
  expect(container.querySelector('tr.skeleton-row').getAttribute('aria-hidden')).toBe('true')
  expect(screen.queryByText('Aucun élément.')).toBeNull()
  rerender(<DataTable columns={columns} rows={rows} empty="Aucun élément." />)
  expect(container.querySelector('table').getAttribute('aria-busy')).toBeNull()
  expect(container.querySelectorAll('tr.skeleton-row')).toHaveLength(0)
})

it('nomme la ligne par un en-tête de ligne et prend la classe de cadre qu’on lui donne', () => {
  const { container } = render(<DataTable wrap="c-table" rows={rows}
    columns={[{ h: 'Nom', rowHeader: true, v: r => r.name }, { h: 'État', v: r => r.state }]} />)
  expect(container.firstChild.className).toBe('c-table')
  const header = screen.getByRole('rowheader', { name: 'Alpha' })
  expect(header.tagName).toBe('TH')
  expect(header.getAttribute('scope')).toBe('row')
  expect(header.dataset.cell).toBe('title')
})

it('une colonne secondaire garde sa colonne et se répète sous le titre, pour le cadre étroit', () => {
  render(<DataTable rows={rows} columns={[
    { h: 'Nom', v: r => r.name },
    { h: 'Responsable', fold: true, v: r => r.owner },
    { h: 'État', cell: 'status', v: r => r.state },
  ]} />)
  const [head] = screen.getAllByRole('columnheader').filter(h => h.textContent === 'Responsable')
  expect(head.className).toBe('col-fold')
  const line = screen.getByText('Bêta').closest('tr')
  expect(line.children[1].className).toBe('col-fold')
  expect(line.children[1].textContent).toBe('Hery')
  expect(line.children[0].querySelector('.row-folded').textContent).toBe('Responsable : Hery')
  // Une valeur vide se lit « — » dans la ligne repliée aussi.
  expect(screen.getByText('Alpha').closest('td').querySelector('.row-folded').textContent).toBe('Responsable : —')
  // Sans colonne secondaire, pas de ligne repliée.
  cleanup()
  const { container } = render(<DataTable rows={rows} columns={[{ h: 'Nom', v: r => r.name }]} />)
  expect(container.querySelector('.row-folded')).toBeNull()
})

it('accepte un contenu d’en-tête (case « tout sélectionner ») et des en-têtes réservés aux lecteurs d’écran', () => {
  const { container } = render(<DataTable headless rows={rows} columns={[
    { h: 'Choisir', cell: 'ref', head: <input type="checkbox" aria-label="Tout sélectionner" />, v: r => <input type="checkbox" aria-label={`Choisir ${r.name}`} /> },
    { h: 'Nom', cell: 'title', v: r => r.name },
  ]} />)
  expect(screen.getByLabelText('Tout sélectionner').closest('th').getAttribute('scope')).toBe('col')
  expect(screen.getByLabelText('Choisir Alpha').closest('td').dataset.cell).toBe('ref')
  expect(container.querySelector('thead').className).toBe('sr-only')
  expect(screen.getAllByRole('columnheader')).toHaveLength(2)
})
