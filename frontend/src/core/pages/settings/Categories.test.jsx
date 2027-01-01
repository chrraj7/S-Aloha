import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Categories from './Categories'

const list = vi.fn(practice => Promise.resolve(practice === 'incident'
  ? [{ id: 1, practice, name: 'Réseau', active: true, usage: 3 }, { id: 2, practice, name: 'Imprimantes', active: false, usage: 0 }]
  : []))
const create = vi.fn(() => Promise.resolve({}))
const update = vi.fn(() => Promise.resolve({}))
const remove = vi.fn(() => Promise.resolve(null))
vi.mock('../../../api', () => ({
  api: { categories: { list: (...a) => list(...a), create: (...a) => create(...a), update: (...a) => update(...a), remove: (...a) => remove(...a) } }
}))
afterEach(() => { cleanup(); vi.clearAllMocks() })

it('ADM-50 : ajouter une catégorie à la pratique affichée', async () => {
  render(<MemoryRouter><Categories /></MemoryRouter>)
  expect(await screen.findByText('1 catégorie(s) active(s) : la catégorie se choisit dans la liste.')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Nouvelle catégorie'), { target: { value: 'Serveur' } })
  fireEvent.click(screen.getByRole('button', { name: 'Ajouter' }))
  await waitFor(() => expect(create).toHaveBeenCalledWith({ practice: 'incident', name: 'Serveur' }))
})

it('ADM-53 : une catégorie utilisée se désactive mais ne se supprime pas', async () => {
  render(<MemoryRouter><Categories /></MemoryRouter>)
  await screen.findByLabelText('Nom de la catégorie Réseau')
  expect(screen.getAllByRole('button', { name: 'Supprimer' })).toHaveLength(1)   // seule « Imprimantes », inutilisée
  fireEvent.click(screen.getByRole('button', { name: 'Désactiver' }))
  await waitFor(() => expect(update).toHaveBeenCalledWith(1, { practice: 'incident', name: 'Réseau', active: false }))
})

it('ADM-51 : sans catégorie active, la saisie est libre', async () => {
  render(<MemoryRouter initialEntries={['/settings/categories?practice=problem']}><Categories /></MemoryRouter>)
  expect(await screen.findByText('Aucune catégorie active : la catégorie se saisit librement.')).toBeTruthy()
  expect(list).toHaveBeenCalledWith('problem')
})

// #1018 : un double-clic n'envoie qu'une demande ; la suppression attend la confirmation.
it('un double-clic sur « Ajouter » ou « Désactiver » n’envoie qu’une demande', async () => {
  create.mockImplementationOnce(() => new Promise(() => {}))
  update.mockImplementationOnce(() => new Promise(() => {}))
  render(<MemoryRouter><Categories /></MemoryRouter>)
  await screen.findByLabelText('Nom de la catégorie Réseau')
  fireEvent.change(screen.getByLabelText('Nouvelle catégorie'), { target: { value: 'Serveur' } })
  const add = screen.getByRole('button', { name: 'Ajouter' })
  fireEvent.click(add)
  fireEvent.click(add)
  const off = screen.getByRole('button', { name: 'Désactiver' })
  fireEvent.click(off)
  fireEvent.click(off)
  await waitFor(() => expect(update).toHaveBeenCalled())
  expect(create).toHaveBeenCalledTimes(1)
  expect(update).toHaveBeenCalledTimes(1)
})

it('la suppression d’une catégorie attend la confirmation', async () => {
  render(<MemoryRouter><Categories /></MemoryRouter>)
  await screen.findByLabelText('Nom de la catégorie Imprimantes')
  fireEvent.click(screen.getByRole('button', { name: 'Supprimer' }))
  const dialog = await screen.findByRole('alertdialog', { name: 'Supprimer la catégorie « Imprimantes » ?' })
  expect(remove).not.toHaveBeenCalled()
  fireEvent.click(within(dialog).getByRole('button', { name: 'Annuler' }))
  await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
  expect(remove).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Supprimer' }))
  fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Supprimer' }))
  await waitFor(() => expect(remove).toHaveBeenCalledWith(2))
})
