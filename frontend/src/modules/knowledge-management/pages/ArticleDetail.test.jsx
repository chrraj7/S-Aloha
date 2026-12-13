import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Lifecycle } from './ArticleDetail'
import { KnownErrorArticle } from '../../problem-management/pages/ProblemDetail'

let role = 'User'
const submit = vi.fn(() => Promise.resolve({}))
const create = vi.fn(() => Promise.resolve({ id: 42, reference: 'KB-2026-0042' }))
const link = vi.fn(() => Promise.resolve({}))
let links = []
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'fara.rasoa', displayName: 'Fara', role }),
  api: {
    knowledge: {
      usage: () => Promise.resolve({ incidents: 3, requests: 1 }),
      submit: (...a) => submit(...a), review: vi.fn(), requestArchive: vi.fn(), create: (...a) => create(...a),
    },
    links: { list: () => Promise.resolve(links), create: (...a) => link(...a) },
  },
}))

afterEach(() => { cleanup(); submit.mockClear(); create.mockClear(); link.mockClear(); role = 'User'; links = [] })

const draft = { id: 5, status: 'Draft', ownerId: null, ownerType: null }

describe('Lifecycle of the article', () => {
  it('KB-21: a writer submits their draft; KB-14: usage shown', async () => {
    render(<Lifecycle article={draft} onSaved={() => {}} />)
    expect(await screen.findByText(/3 incident\(s\) and 1 request\(s\)/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Submit for publication' }))
    await waitFor(() => expect(submit).toHaveBeenCalledWith(5))
  })

  it('KB-21: a manager publishes directly, without a submission button', () => {
    role = 'Manager'
    render(<Lifecycle article={draft} onSaved={() => {}} />)
    expect(screen.queryByRole('button', { name: 'Submit for publication' })).toBeNull()
  })

  it('KB-17: only the owner (or a manager) sees the review', () => {
    const published = { id: 6, status: 'Published', reviewDate: '2020-01-01T00:00:00Z' }
    render(<Lifecycle article={{ ...published, ownerType: 'User', ownerId: 'autre.personne' }} onSaved={() => {}} />)
    expect(screen.queryByRole('button', { name: "Confirm the article" })).toBeNull()
    cleanup()
    render(<Lifecycle article={{ ...published, ownerType: 'User', ownerId: 'Fara.Rasoa' }} onSaved={() => {}} />)
    expect(screen.getByRole('button', { name: "Confirm the article" })).toBeTruthy()
    expect(screen.getByText(/overdue/)).toBeTruthy()
  })
})

describe("Article d'erreur connue (PRB-30, KB-12)", () => {
  const problem = { id: 9, reference: 'PRB-2026-0009', title: 'VPN instable', status: 'Known error',
    description: 'Coupures', knownErrorWorkaround: 'Relancer le client', category: 'Network', affectedService: 'VPN' }

  it('creates the article from the problem and links it', async () => {
    render(<MemoryRouter><KnownErrorArticle p={problem} /></MemoryRouter>)
    fireEvent.click(await screen.findByRole('button', { name: "Create the known error article" }))
    await waitFor(() => expect(link).toHaveBeenCalledWith({ fromType: 'problem', fromId: 9, toReference: 'KB-2026-0042' }))
    const dto = create.mock.calls[0][0]
    expect(dto.articleType).toBe('Known error')
    expect(dto.content).toContain('Relancer le client')
  })

  it('points to the article when it already exists', async () => {
    links = [{ type: 'article', id: 3, reference: 'KB-2026-0003', title: 'VPN instable', status: 'Published' }]
    render(<MemoryRouter><KnownErrorArticle p={problem} /></MemoryRouter>)
    expect(await screen.findByText('KB-2026-0003')).toBeTruthy()
    expect(screen.queryByRole('button')).toBeNull()
  })
})
