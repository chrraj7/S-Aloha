import React from 'react'
import { readFileSync, readdirSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import RecordForm from './RecordForm'
import Attachments from './Attachments'
import LinkedItems from './LinkedItems'

// Chantier F15, étape 1a : libellés et clavier (constats 44, 45 et 46 de l'audit du contenu des pages).
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'agent', role: 'Manager' }),
  api: {
    attachments: {
      list: () => Promise.resolve({ enabled: true, maxFileMb: 1, extensions: ['.pdf'], items: [] }),
      upload: () => Promise.resolve({}), remove: () => Promise.resolve(null), contentUrl: (id) => `/api/attachments/${id}/content`,
    },
    links: {
      list: () => Promise.resolve([{ linkId: 3, type: 'problem', id: 12, reference: 'PRB-2026-0012', title: 'Coupures VPN', status: 'En analyse', hidden: false }]),
    },
    directory: { search: () => Promise.resolve([]) },
  },
}))
afterEach(() => { cleanup(); vi.restoreAllMocks() })

// Vitest se lance depuis frontend/ : le code de l'interface est dans src/.
const SRC = join(process.cwd(), 'src')
const sources = (dir) => readdirSync(dir).flatMap((n) => {
  const p = join(dir, n)
  if (statSync(p).isDirectory()) return sources(p)
  return /\.jsx$/.test(n) && !/\.test\.jsx$/.test(n) ? [p] : []
})

it('constat 46 : aucun libellé orphelin dans le code (<label>Texte</label> sans htmlFor ni contrôle à l’intérieur)', () => {
  const orphelins = sources(SRC).flatMap((p) => {
    const lignes = readFileSync(p, 'utf8').split('\n')
    return lignes.flatMap((l, i) => (/<label>[^<]*<\/label>/.test(l) ? [`${relative(SRC, p)}:${i + 1}`] : []))
  })
  expect(orphelins).toEqual([])
})

it('constat 46 : chaque champ du formulaire commun porte son libellé, son obligation et son aide', () => {
  const fields = [
    { key: 'title', label: 'Titre', required: true, hint: 'Une phrase courte' },
    { key: 'impact', label: 'Impact', type: 'select', options: ['Faible', 'Élevé'] },
    { key: 'isMajor', label: 'Gravité', type: 'checkbox', checkboxLabel: 'Incident majeur' },
    { key: 'ownerId', label: 'Responsable', type: 'person', nameKey: 'ownerDisplayName' },
  ]
  const form = { title: '', impact: '', isMajor: false, ownerId: '', ownerDisplayName: '' }
  render(<RecordForm fields={fields} form={form} onChange={() => {}} creating />)
  const titre = screen.getByLabelText('Titre *')
  expect(titre.getAttribute('aria-required')).toBe('true')
  expect(document.getElementById(titre.getAttribute('aria-describedby')).textContent).toBe('Une phrase courte')
  expect(screen.getByLabelText('Impact').tagName).toBe('SELECT')
  expect(screen.getByLabelText(/Incident majeur/).type).toBe('checkbox')
  // Le champ de l'annuaire (DirectoryPicker) reçoit l'identifiant du libellé.
  expect(screen.getByLabelText('Responsable').tagName).toBe('INPUT')
})

it('constat 44 : « Joindre un fichier » est un bouton, au clavier, qui ouvre le sélecteur', async () => {
  const click = vi.spyOn(HTMLInputElement.prototype, 'click').mockImplementation(() => {})
  render(<Attachments type="incident" id={7} />)
  const bouton = await screen.findByRole('button', { name: '+ Joindre un fichier' })
  bouton.focus()
  expect(document.activeElement).toBe(bouton)
  fireEvent.click(bouton)
  expect(click).toHaveBeenCalledTimes(1)
})

it('constat 45 : le champ de liaison a un libellé ; « × » dit ce qu’il retire', async () => {
  render(<MemoryRouter><LinkedItems type="incident" id={7} /></MemoryRouter>)
  expect(await screen.findByRole('button', { name: 'Retirer le lien vers PRB-2026-0012' })).toBeTruthy()
  expect(screen.getByLabelText("Référence de l'enregistrement à lier").tagName).toBe('INPUT')
})
