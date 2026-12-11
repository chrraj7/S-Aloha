import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import DataTable from './DataTable'

afterEach(cleanup)

const rows = [{ id: 1, name: 'Alpha', owner: null, state: 'Actif' }, { id: 2, name: 'Bêta', owner: 'Hery', state: '' }]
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
  expect(cells).toEqual([['Alpha', '—', 'Actif', 'Ouvrir Alpha'], ['Bêta', 'Hery', '—', 'Ouvrir Bêta']])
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
