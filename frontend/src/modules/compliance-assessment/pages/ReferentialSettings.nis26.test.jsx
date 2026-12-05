import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import ReferentialSettings from './ReferentialSettings'
import Synthesis from '../components/Synthesis'

const referential = (over = {}) => ({
  version: 'ReCyF 2.6', source: 'Importée', importedBy: 'Hery', importedAt: '2026-12-05T10:00:00Z',
  embeddedVersion: 'ReCyF v2.5 du 17/03/2026 (version de travail)', newerEmbedded: false,
  requirements: 2, withText: 1, withLevel: 1, lastImport: null,
  objectives: [{ id: 1, title: 'Recensement', pillar: 'Gouvernance', requirements: [
    { id: 11, code: '1.1-EI/EE', theme: 'Recensement des SI', forImportant: true, forEssential: true, isoControls: '', text: 'Texte', level: 2 },
    { id: 12, code: '1.2-EI/EE', theme: 'Recensement des SI', forImportant: true, forEssential: true, isoControls: '', text: null, level: null },
  ] }],
  ...over,
})

const importStructure = vi.fn()
const setLevel = vi.fn(() => Promise.resolve({ id: 12, code: '1.2-EI/EE', level: 3 }))
let current = referential()

vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'hery', displayName: 'Hery', role: 'Admin' }),
  api: {
    compliance: {
      referential: () => Promise.resolve(current),
      importText: () => Promise.resolve({}),
      importStructure: (...a) => importStructure(...a),
      exportStructure: () => Promise.resolve({ version: 'ReCyF 2.6', csv: 'Code' }),
      restoreEmbedded: () => Promise.resolve({}),
      setLevel: (...a) => setLevel(...a),
    },
    assessments: {
      score: () => Promise.resolve({
        percent: 83.3, maturity: { level: 4, name: 'Maîtrisé et mesuré' }, maturityRule: 'Seuils', withoutLevel: 3,
        applicable: 4, answered: 4, notApplicable: 0, pillars: [], objectives: [], gaps: [] }),
    },
  },
}))

afterEach(() => { cleanup(); vi.clearAllMocks(); current = referential() })

const pick = (file) => fireEvent.change(screen.getByLabelText('Fichier'), { target: { files: [file] } })

describe('Référentiel NIS 2 configurable (NIS-26 à NIS-28)', () => {
  it('NIS-26 : vérifie un classeur (aperçu), puis enregistre la version', async () => {
    importStructure.mockResolvedValueOnce({
      preview: true, version: 'ReCyF 2.7', objectives: 1, requirements: 2, added: 1, updated: 1, retired: 0,
      withText: 1, withLevel: 1, hasText: true, hasLevel: true,
      sample: [{ code: 'N.1-EE', objective: 1, pillar: 'Gouvernance', theme: 'Nouveau', targets: 'EE', level: 3 }] })
      .mockResolvedValueOnce({ preview: false, version: 'ReCyF 2.7', objectives: 1, requirements: 2, added: 1, updated: 1,
        retired: 0, withText: 1, withLevel: 1, hasText: true, hasLevel: true, sample: [] })
    render(<ReferentialSettings />)
    expect(await screen.findByText('importée')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Libellé de la version'), { target: { value: 'ReCyF 2.7' } })
    pick(new File(['PK'], 'structure.xlsx'))
    fireEvent.click(screen.getByRole('button', { name: 'Vérifier' }))
    await waitFor(() => expect(importStructure).toHaveBeenCalledWith(
      expect.objectContaining({ fileName: 'structure.xlsx', version: 'ReCyF 2.7', preview: true, content: expect.any(String) })))
    expect(await screen.findByText(/rien n'est encore enregistré/)).toBeTruthy()
    expect(screen.getByText('N.1-EE')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Enregistrer la version « ReCyF 2.7 »' }))
    await waitFor(() => expect(importStructure).toHaveBeenLastCalledWith(expect.objectContaining({ preview: false })))
  })

  it('NIS-26 : un fichier refusé liste chaque ligne fautive', async () => {
    importStructure.mockRejectedValueOnce(Object.assign(new Error('1 ligne(s) refusée(s) : rien n\'est enregistré.'),
      { body: { errors: [{ line: 3, message: 'pilier « Détection » inconnu' }] } }))
    render(<ReferentialSettings />)
    await screen.findByText('importée')
    fireEvent.change(screen.getByLabelText('Libellé de la version'), { target: { value: 'ReCyF 2.7' } })
    pick(new File(['Code'], 'structure.csv'))
    fireEvent.click(screen.getByRole('button', { name: 'Vérifier' }))
    expect(await screen.findByText('Ligne 3 : pilier « Détection » inconnu')).toBeTruthy()
    expect(screen.queryByRole('button', { name: /Enregistrer la version/ })).toBeNull()
  })

  it('NIS-22 : une structure embarquée plus récente est signalée', async () => {
    current = referential({ newerEmbedded: true })
    render(<ReferentialSettings />)
    expect(await screen.findByText(/structure embarquée plus récente/)).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Revenir à la structure embarquée' })).toBeTruthy()
  })

  it('NIS-27 : l\'Admin règle le niveau d\'une exigence', async () => {
    render(<ReferentialSettings />)
    fireEvent.click(await screen.findByRole('button', { name: /Recensement/ }))
    fireEvent.change(screen.getByLabelText('Niveau de 1.2-EI/EE'), { target: { value: '3' } })
    await waitFor(() => expect(setLevel).toHaveBeenCalledWith(12, 3))
  })

  it('NIS-28 : la synthèse dit la règle de la maturité et les exigences sans niveau', async () => {
    render(<Synthesis assessment={{ id: 5 }} onChanged={() => {}} />)
    expect(await screen.findByText('par seuils de score')).toBeTruthy()
    expect(screen.getByText(/3 exigence\(s\) évaluée\(s\) sans niveau/)).toBeTruthy()
  })
})
