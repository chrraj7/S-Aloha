import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Health from './Health'
import AuditLog from './AuditLog'

const audit = vi.fn(() => Promise.resolve({ total: 1, page: 1, pageSize: 100, items: [
  { id: 1, at: '2026-10-19T10:00:00Z', authorDisplayName: 'Hery', entityType: 'incident', entityId: 4, reference: 'INC-2026-0004',
    action: 'Modification', field: 'status', oldValue: 'Nouveau', newValue: 'En cours', reason: null }] }))
const auditExport = vi.fn(() => Promise.resolve())
const report = (components, state = 'Dégradé') => ({ state, version: '0.3.0', commit: 'abc123', environment: 'Production',
  startedAt: '2026-10-19T08:00:00Z', checkedAt: '2026-10-19T10:00:00Z', components })
const usual = [
  { name: 'Base de données', state: 'OK', message: 'Connectée, schéma à jour.', durationMs: 12 },
  { name: 'Annuaire', state: 'Dégradé', message: 'Lent', durationMs: 900 },
  { name: 'Conteneur « features »', state: 'OK', message: 'Joignable.', durationMs: 0 }]
const health = vi.fn(() => Promise.resolve(report(usual)))
vi.mock('../../../api', () => ({
  api: { admin: {
    health: (...a) => health(...a),
    audit: (...a) => audit(...a), auditExport: (...a) => auditExport(...a) } }
}))
afterEach(() => { cleanup(); audit.mockClear(); health.mockClear() })
const group = name => screen.findByRole('region', { name })

it('Santé : état global, version et chaque composant', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  expect(await screen.findByText('Base de données')).toBeTruthy()
  // ADM-21 : la version déployée, dans sa carte.
  const version = await group('Version déployée')
  expect(within(version).getByText('Version').nextSibling.textContent).toBe('0.3.0')
  expect(within(version).getByText('Commit').nextSibling.textContent).toBe('abc123')
  expect(within(version).getByText('Environnement').nextSibling.textContent).toBe('Production')
  // L'état global, celui du groupe touché et celui du composant.
  expect(screen.getAllByText('Dégradé').length).toBe(3)
  expect(within(await group('État général')).getByText('Dégradé')).toBeTruthy()
})

it('Santé : l’état général nomme ce qui ne va pas, et le composant en cause passe en tête de son groupe', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  expect((await group('État général')).textContent).toContain('1 composant dégradé : Annuaire.')
  const base = await group('Socle')
  expect(within(base).getAllByRole('rowheader').map(c => c.textContent)).toEqual(['Annuaire', 'Base de données'])
  expect(within(base).getByRole('heading', { name: /Socle/ }).textContent).toContain('Dégradé')
  // Un groupe sans défaut ne porte pas de badge.
  expect(within(await group('Fonctionnalités optionnelles')).getByRole('heading', { level: 2 }).textContent).toBe('Fonctionnalités optionnelles')
  cleanup()
  health.mockResolvedValueOnce(report([usual[0], { name: 'Stockage des pièces jointes (S3)', state: 'Hors service', message: 'Connexion refusée.', durationMs: 3 }], 'Hors service'))
  render(<MemoryRouter><Health /></MemoryRouter>)
  expect((await group('État général')).textContent).toContain('1 composant hors service : Stockage des pièces jointes (S3).')
  cleanup()
  health.mockResolvedValueOnce(report([usual[0], usual[2]], 'OK'))
  render(<MemoryRouter><Health /></MemoryRouter>)
  expect((await group('État général')).textContent).toContain('Tout fonctionne : 2 composants vérifiés.')
})

it('Santé : composants rangés par groupe, un inconnu jamais perdu, une durée seulement quand elle est mesurée', async () => {
  health.mockResolvedValueOnce(report([usual[0],
    { name: 'Messagerie (SMTP)', state: 'OK', message: 'Activée.', durationMs: 0.4 },
    { name: 'Notifications datées', state: 'OK', message: 'À l’heure.', durationMs: 0 },
    { name: 'Relevé de la capacité de reconstruction', state: 'OK', message: 'À l’heure.', durationMs: 0 },
    { name: 'Index de recherche', state: 'Dégradé', message: '9 enregistrements indexés sur 10 attendus.', durationMs: 3 },
    { name: 'Fonctionnalité : CMDB assistée', state: 'OK', message: 'Activée.', durationMs: 0 },
    { name: 'Sonde nouvelle', state: 'OK', message: 'Répond.', durationMs: 2.6 }], 'OK'))
  render(<MemoryRouter><Health /></MemoryRouter>)
  const cells = async (name, row) => within(within(await group(name)).getByRole('rowheader', { name: row }).closest('tr')).getAllByRole('cell').map(c => c.textContent)
  expect(await cells('Socle', 'Base de données')).toEqual(['OK', 'Connectée, schéma à jour.', '12 ms'])
  expect(await cells('Services reliés', 'Messagerie (SMTP)')).toEqual(['OK', 'Activée.', '< 1 ms'])
  expect(await cells('Tâches de fond', 'Notifications datées')).toEqual(['OK', 'À l’heure.', '—'])
  // SCM-32 : le relevé hebdomadaire de la capacité de reconstruction est une tâche de fond.
  expect(await cells('Tâches de fond', 'Relevé de la capacité de reconstruction')).toEqual(['OK', 'À l’heure.', '—'])
  // #824 : l'état de l'index de recherche est celui de son indexation en tâche de fond.
  expect(await cells('Tâches de fond', 'Index de recherche')).toEqual(['Dégradé', '9 enregistrements indexés sur 10 attendus.', '3 ms'])
  // Dans son groupe, une fonctionnalité ne répète pas « Fonctionnalité : ».
  expect(await cells('Fonctionnalités optionnelles', 'CMDB assistée')).toEqual(['OK', 'Activée.', '—'])
  expect(await cells('Autres composants', 'Sonde nouvelle')).toEqual(['OK', 'Répond.', '3 ms'])
})

it('Santé : « Vérifier à nouveau » relit l’état', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  fireEvent.click(within(await group('État général')).getByRole('button', { name: 'Vérifier à nouveau' }))
  await waitFor(() => expect(health).toHaveBeenCalledTimes(2))
})

it('Journal d\'audit : lignes liées à la fiche, filtres envoyés à l\'API, export', async () => {
  render(<MemoryRouter><AuditLog /></MemoryRouter>)
  expect((await screen.findByText('INC-2026-0004')).closest('a').getAttribute('href')).toBe('/incidents/4')
  fireEvent.change(screen.getByLabelText('Auteur'), { target: { value: 'hery' } })
  fireEvent.click(screen.getByRole('button', { name: 'Filtrer' }))
  await waitFor(() => expect(audit).toHaveBeenLastCalledWith(expect.objectContaining({ author: 'hery', page: 1 })))
  fireEvent.click(screen.getByRole('button', { name: 'Exporter (CSV / Excel)' }))
  expect(auditExport).toHaveBeenCalledWith(expect.objectContaining({ author: 'hery' }))
})

it('constat 82 : le groupe des conteneurs et des fonctionnalités renvoie à Fonctionnalités optionnelles, les autres non', async () => {
  render(<MemoryRouter><Health /></MemoryRouter>)
  const optional = await group('Fonctionnalités optionnelles')
  expect(within(optional).getByRole('rowheader', { name: 'Conteneur « features »' })).toBeTruthy()
  expect(within(optional).getByRole('link', { name: 'Régler les fonctionnalités optionnelles' }).getAttribute('href')).toBe('/admin/features')
  expect((await group('Socle')).querySelector('a')).toBeNull()
})
