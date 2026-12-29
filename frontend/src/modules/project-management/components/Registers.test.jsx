import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { Deliverables, Issues, Milestones, Phases, Risks } from './Registers'

const ROWS = {
  phases: [{ id: 1, order: 1, name: 'Spécification', status: 'Terminée' }, { id: 2, order: 2, name: 'Réalisation', status: 'En cours' },
    { id: 3, order: 3, name: 'Recette', status: 'À venir' }],
  milestones: [{ id: 1, name: 'Cadrage', dueDate: '2020-01-10', achievedAt: '2020-01-09T10:00:00Z' },
    { id: 2, name: 'Pilote', dueDate: '2020-02-10', achievedAt: null }, { id: 3, name: 'Généralisation', dueDate: '2099-01-10', achievedAt: null }],
  deliverables: [{ id: 1, name: 'Cahier des charges', status: 'À produire' }, { id: 2, name: 'Maquette', status: 'En cours' },
    { id: 3, name: 'Dossier de tests', status: 'Livré' }, { id: 4, name: 'Guide', status: 'Validé' }],
  risks: [{ id: 1, title: 'Retard fournisseur', probability: 4, impact: 4, score: 16, response: 'Réduire', status: 'Ouvert' },
    { id: 2, title: 'Départ du référent', probability: 5, impact: 4, score: 20, response: 'Accepter', status: 'Clos' }],
  issues: [{ id: 1, title: 'Périmètre', type: 'Hors spécification', severity: 'Moyenne', status: 'Ouvert' },
    { id: 2, title: 'Licence', type: 'Problème ou préoccupation', severity: 'Faible', status: 'En traitement' },
    { id: 3, title: 'Accès', type: 'Demande de changement', severity: 'Faible', status: 'Clos' }],
}

vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'tiana.ravelo', displayName: 'Tiana', role: 'User' }),
  api: { projects: { parts: (id, segment) => ({ list: () => Promise.resolve(ROWS[segment]) }) } },
}))

afterEach(cleanup)

const project = { id: 3, status: 'En cours', components: 'phases', ownerType: 'User', ownerId: 'tiana.ravelo' }
/** La classe du badge qui porte ce libellé : la tonalité qu'on voit à l'écran. */
const tone = async (label) => (await screen.findByText(label)).className

describe('Registres : un statut s\'affiche par StatusBadge, avec sa tonalité (#502)', () => {
  it('phases', async () => {
    render(<Phases project={project} />)
    expect(await tone('Terminée')).toBe('badge t-done')
    expect(await tone('En cours')).toBe('badge t-progress')
    expect(await tone('À venir')).toBe('badge t-new')
  })
  it('jalons : atteint, en retard, à venir', async () => {
    render(<Milestones project={project} />)
    expect(await tone('Atteint')).toBe('badge t-done')
    expect(await tone('En retard')).toBe('badge t-bad')
    expect(await tone('À venir')).toBe('badge t-new')
  })
  it('livrables', async () => {
    render(<Deliverables project={project} />)
    expect(await tone('À produire')).toBe('badge t-new')
    expect(await tone('En cours')).toBe('badge t-progress')
    expect(await tone('Livré')).toBe('badge t-wait')
    expect(await tone('Validé')).toBe('badge t-done')
  })
  it('risques : statut, et score critique seulement sur un risque ouvert', async () => {
    render(<Risks project={project} />)
    expect(await tone('Ouvert')).toBe('badge t-progress')
    expect(await tone('Clos')).toBe('badge t-closed')
    expect(await tone('16 critique')).toBe('badge t-bad')
    expect(screen.queryByText('20 critique')).toBeNull()
  })
  it('incidents projet', async () => {
    render(<Issues project={project} />)
    expect(await tone('Ouvert')).toBe('badge t-progress')
    expect(await tone('En traitement')).toBe('badge t-progress')
    expect(await tone('Clos')).toBe('badge t-closed')
  })
})
