import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const source = { publisher: 'ANSSI', title: 'Préparer la remédiation', collection: 'Cyberattaques et remédiation', version: 'version 1.0, janvier 2026',
  licence: 'Licence Ouverte / Open Licence 2.0 (Etalab)', url: 'https://cyber.gouv.fr/x', notice: 'Cette reprise n\'engage pas l\'ANSSI.' }
const point = (pointId, reference, title, more = {}) => ({ pointId, reference, theme: 'Thème', title, description: '', origin: 'Guide de l\'ANSSI', sensitive: false,
  status: 'À faire', effective: 'À faire', toReviewWhy: null, reason: null, ownerType: null, ownerId: null, ownerDisplayName: null, hasNote: false, note: null, articles: [],
  reviewedOn: null, reviewDueOn: null, ...more })
const state = (more = {}) => ({
  perimeter: { id: 1, name: 'Organisation' }, holder: { id: 1, name: 'Organisation' }, follows: false, canEdit: true, rate: { ready: 1, total: 3, percent: 33.3 }, source,
  points: [
    point(21, 'VIII.c', 'Cas des identifiants « bris de glace »', { sensitive: true }),
    point(22, 'IX.a', 'Médias d\'installation', { status: 'Prêt', effective: 'À revoir', toReviewWhy: 'Tous ses articles sont archivés ou en revue échue.', ownerDisplayName: 'Hery Rakoto',
      articles: [{ id: 4, reference: 'KB-2026-0004', title: 'Où sont les médias', status: 'Archivé', reviewDate: null, usable: false }], reviewedOn: '2027-01-10T00:00:00Z', reviewDueOn: '2028-01-10T00:00:00Z' }),
    point(23, 'IX.b', 'Licences', { status: 'Prêt', effective: 'Prêt', hasNote: true, note: 'Classeur bleu, armoire du service.' }),
    point(16, 'VII.a', 'Assurance', { status: 'Sans objet', effective: 'Sans objet', reason: 'Pas d\'assurance cyber.' }),
  ], ...more })
const preparation = vi.fn(() => Promise.resolve(state()))
const savePreparation = vi.fn(() => Promise.resolve({}))
const list = vi.fn(({ q }) => Promise.resolve(q === 'KB-2026-0012' ? [{ id: 12, reference: 'KB-2026-0012' }] : []))
vi.mock('../../../api', () => ({ api: {
  continuity: { preparation: (...a) => preparation(...a), savePreparation: (...a) => savePreparation(...a) }, knowledge: { list: (...a) => list(...a) }, directory: { search: () => Promise.resolve([]) } } }))

import Preparation from './Preparation'

afterEach(() => { cleanup(); preparation.mockClear(); savePreparation.mockClear(); list.mockClear() })
const show = () => render(<MemoryRouter><Preparation /></MemoryRouter>)

it('SCM-41 : le taux, l\'état de chaque point, sa preuve et la source', async () => {
  show()
  expect(await screen.findByText('1 point(s) prêt(s) et à jour sur 3, hors sans objet')).toBeTruthy()
  // Le taux s'écrit à la française, comme au poste de pilotage.
  expect(screen.getByText('33,3')).toBeTruthy()
  expect(screen.queryByText('33.3')).toBeNull()
  expect(screen.getByText('Tous ses articles sont archivés ou en revue échue.')).toBeTruthy()
  expect(screen.getByRole('link', { name: 'KB-2026-0004' }).getAttribute('href')).toBe('/knowledge/4')
  expect(screen.getByText('Classeur bleu, armoire du service.')).toBeTruthy()
  expect(screen.getByText('Pas d\'assurance cyber.')).toBeTruthy()
  expect(screen.getByText('Sensible')).toBeTruthy()
  expect(screen.getByText(/n'engage pas l'ANSSI/)).toBeTruthy()
})

it('SCM-41 : tenir un point — articles résolus par leur référence, mention seule pour un point sensible', async () => {
  show()
  fireEvent.click(await screen.findByRole('button', { name: 'Tenir Médias d\'installation' }))
  let form = screen.getByRole('form', { name: 'Tenir le point Médias d\'installation' })
  fireEvent.change(within(form).getByLabelText('Articles de connaissance Publiés'), { target: { value: 'kb-2026-0012' } })
  fireEvent.click(within(form).getByLabelText(/Revu aujourd’hui/))
  fireEvent.click(within(form).getByRole('button', { name: 'Enregistrer l’état' }))
  await waitFor(() => expect(savePreparation).toHaveBeenCalledWith(22, 1, expect.objectContaining({ status: 'Prêt', articleIds: [12], reviewed: true })))
  expect(await screen.findByText('État enregistré.')).toBeTruthy()

  // Une référence inconnue se lit avant tout envoi.
  savePreparation.mockClear()
  fireEvent.click(screen.getByRole('button', { name: 'Tenir Médias d\'installation' }))
  form = screen.getByRole('form', { name: 'Tenir le point Médias d\'installation' })
  fireEvent.change(within(form).getByLabelText('Articles de connaissance Publiés'), { target: { value: 'KB-2026-9999' } })
  fireEvent.click(within(form).getByRole('button', { name: 'Enregistrer l’état' }))
  expect((await screen.findByRole('alert')).textContent).toBe('Article KB-2026-9999 introuvable.')
  expect(savePreparation).not.toHaveBeenCalled()

  // Point sensible : pas de champ d'articles, la mention seule.
  fireEvent.click(screen.getByRole('button', { name: 'Tenir Cas des identifiants « bris de glace »' }))
  form = screen.getByRole('form', { name: 'Tenir le point Cas des identifiants « bris de glace »' })
  fireEvent.change(within(form).getByLabelText('État'), { target: { value: 'Prêt' } })
  expect(within(form).queryByLabelText('Articles de connaissance Publiés')).toBeNull()
  expect(within(form).getByText(/Point sensible : sa preuve ne se publie pas/)).toBeTruthy()
  fireEvent.change(within(form).getByLabelText('Mention'), { target: { value: 'Enveloppe scellée.' } })
  fireEvent.click(within(form).getByRole('button', { name: 'Enregistrer l’état' }))
  await waitFor(() => expect(savePreparation).toHaveBeenCalledWith(21, 1, expect.objectContaining({ status: 'Prêt', note: 'Enveloppe scellée.', articleIds: [] })))
})

it('SCM-41 : un périmètre qui suit l\'organisation lit son état sans le tenir, ni lire les mentions', async () => {
  preparation.mockImplementationOnce(() => Promise.resolve(state({ perimeter: { id: 7, name: 'Agence' }, follows: true, canEdit: false,
    points: [point(23, 'IX.b', 'Licences', { status: 'Prêt', effective: 'Prêt', hasNote: true })] })))
  show()
  expect(await screen.findByText(/« Agence » suit l’état de préparation de l’organisation/)).toBeTruthy()
  expect(screen.getByText('Mention lue des gestionnaires de « Organisation »')).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Tenir Licences' })).toBeNull()
})

it('SCM-41, PER-08 : un article masqué se lit sans référence ni lien, et ne part pas dans le formulaire', async () => {
  const hidden = { id: 0, reference: '', title: 'Enregistrement d\'un autre périmètre', status: '', reviewDate: null, usable: false, hidden: true }
  preparation.mockImplementation(() => Promise.resolve(state({ points: [point(22, 'IX.a', 'Médias d\'installation', { status: 'Prêt', effective: 'À revoir',
    articles: [hidden, { id: 12, reference: 'KB-2026-0012', title: 'Armoire forte', status: 'Publié', reviewDate: null, usable: true }] })] })))
  try {
    show()
    expect(await screen.findByText('Enregistrement d\'un autre périmètre')).toBeTruthy()
    expect(screen.getAllByRole('link').map(l => l.getAttribute('href'))).not.toContain('/knowledge/0')
    fireEvent.click(screen.getByRole('button', { name: 'Tenir Médias d\'installation' }))
    const form = screen.getByRole('form', { name: 'Tenir le point Médias d\'installation' })
    expect(within(form).getByLabelText('Articles de connaissance Publiés').value).toBe('KB-2026-0012')
  } finally { preparation.mockImplementation(() => Promise.resolve(state())) }
})
