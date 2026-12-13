import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import KnowledgeSearch from './KnowledgeSearch'
import SimilarCases from './SimilarCases'
import SearchIndexAdmin from '../pages/SearchIndexAdmin'

const query = vi.fn(() => Promise.resolve([
  { type: 'article', id: 3, reference: 'KB-2026-0003', title: 'Lenteurs de la messagerie', status: 'Published',
    snippet: 'La purge hebdomadaire fragmente l\'index.', score: 0.03, lexical: false, semantic: true },
  { type: 'problem', id: 7, reference: 'PRB-2026-0007', title: 'Purge Exchange', status: 'Known error',
    snippet: 'Contournement: relancer la purge.', score: 0.02, lexical: true, semantic: true },
]))
const status = vi.fn(() => Promise.resolve({ embeddings: { enabled: true, model: 'bge-m3', reachable: false }, vectors: 0,
  sources: [{ type: 'article', records: 2, passages: 3, withVector: 0 }], lastIndexedAt: null }))
vi.mock('../../api', () => ({ api: { search: {
  query: (...a) => query(...a),
  similar: () => Promise.resolve([]),
  status: (...a) => status(...a),
  reindex: vi.fn(),
} } }))

afterEach(cleanup)

it('"Search first" shows the results and how they were found', async () => {
  render(<MemoryRouter><KnowledgeSearch /></MemoryRouter>)
  fireEvent.change(screen.getByLabelText('Describe the symptom'), { target: { value: 'courriel lent' } })
  // Design audit, A33: this search is no longer named like the register's filter, placed below it.
  expect(screen.queryByRole('button', { name: 'Search' })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Find' }))
  expect(query).toHaveBeenCalledWith('courriel lent')
  expect((await screen.findByText('KB-2026-0003')).closest('a').getAttribute('href')).toBe('/knowledge/3')
  expect(screen.getByText('same topic')).toBeTruthy()          // found by the vector alone
  expect(screen.getByText('same words, same topic')).toBeTruthy()
})

it('"Similar cases" says so when there are none', async () => {
  render(<MemoryRouter><SimilarCases type="incident" id={4} /></MemoryRouter>)
  expect(await screen.findByText(/No similar case/)).toBeTruthy()
})

it('the administration flags an unreachable embedding service', async () => {
  render(<MemoryRouter><SearchIndexAdmin /></MemoryRouter>)
  expect(await screen.findByText('Embeddings service unreachable')).toBeTruthy()
  expect(screen.getByText(/by keywords only/)).toBeTruthy()
})

it('the administration says that the vectors are compared in PostgreSQL (ADR-0022)', async () => {
  status.mockResolvedValueOnce({ embeddings: { enabled: true, model: 'bge-m3', reachable: true }, vectors: 3,
    sources: [{ type: 'article', records: 2, passages: 3, withVector: 3 }], lastIndexedAt: null })
  render(<MemoryRouter><SearchIndexAdmin /></MemoryRouter>)
  expect(await screen.findByText('3 vectorised passage(s), compared in PostgreSQL (pgvector).')).toBeTruthy()
})
