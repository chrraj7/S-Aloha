import React, { useState } from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'

vi.mock('../../api', () => ({ api: {}, getUser: () => ({ role: 'Manager' }) }))

import RecordForm, { toForm, toPayload } from './RecordForm'
import { display } from './RecordBlocks'
import { nextSteps } from './RecordActions'

afterEach(cleanup)

const fields = [{
  key: 'serviceIds', label: 'Services visés', type: 'checklist', numeric: true, required: true, hint: 'Au moins un.',
  read: r => r.services?.map(s => s.id), options: [{ value: 3, label: 'Messagerie' }, { value: 7, label: 'Paie' }],
}]
const record = { services: [{ id: 7, title: 'Paie' }] }

it('un champ à choix multiples lit ses valeurs de l\'enregistrement et les envoie en tableau', () => {
  expect(toForm(fields, record)).toEqual({ serviceIds: [7] })
  expect(toForm(fields)).toEqual({ serviceIds: [] })
  expect(toPayload(fields, { serviceIds: ['3', 7] })).toEqual({ serviceIds: [3, 7] })
  // En lecture : les libellés des choix cochés ; rien de coché, rien d'affiché.
  expect(display(fields[0], record)).toBe('Paie')
  expect(display(fields[0], { services: [{ id: 7 }, { id: 99 }] })).toBe('Paie, 99')
  expect(display(fields[0], { services: [] })).toBeNull()
})

it('se saisit par une case par choix, dans un groupe nommé', () => {
  function Form() {
    const [f, setF] = useState(toForm(fields, record))
    return <><RecordForm fields={fields} form={f} onChange={p => setF(x => ({ ...x, ...p }))} /><output>{JSON.stringify(f.serviceIds)}</output></>
  }
  render(<Form />)
  const group = screen.getByRole('group', { name: 'Services visés *' })
  expect(within(group).getByLabelText('Paie').checked).toBe(true)
  expect(within(group).getByText('Au moins un.')).toBeTruthy()
  fireEvent.click(within(group).getByLabelText('Messagerie'))
  expect(screen.getByRole('status').textContent).toBe('[7,3]')
  fireEvent.click(within(group).getByLabelText('Paie'))
  expect(screen.getByRole('status').textContent).toBe('[3]')
})

it('sans choix possible, le dit', () => {
  render(<RecordForm fields={[{ ...fields[0], options: [], emptyOptions: 'Aucun service En service au catalogue.' }]} form={{ serviceIds: [] }} onChange={() => {}} />)
  expect(screen.getByText('Aucun service En service au catalogue.')).toBeTruthy()
})

it('une étape à action propre n\'est pas proposée en bouton d\'en-tête', () => {
  const config = { statuses: [{ value: 'Préparé' }, { value: 'Réalisé', ownAction: true }, { value: 'Annulé' }, { value: 'Validé', manager: true }] }
  const graph = { Préparé: ['Réalisé', 'Annulé', 'Validé'] }
  expect(nextSteps(config, graph, { status: 'Préparé' }, false)).toEqual(['Annulé'])
  expect(nextSteps(config, graph, { status: 'Préparé' }, true)).toEqual(['Annulé', 'Validé'])
})
