import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ProblemsTab, { problemsCsv } from './reporting/ProblemsTab'

afterEach(cleanup)

const data = {
  kpis: { open: 3, knownErrors: 1, incidentsPerProblem: 2, rcaPending: 0, rootCauseRate: 75, recurrences: 1 },
  topServices: [], funnel: [{ stage: 'Identifié', count: 1 }],
  actions: { open: 0, overdue: 0, done: 0, overdueList: [] },
  topProblems: [{ id: 4, reference: 'PRB-2026-0004', title: 'Certificat expiré', status: 'Resolved', incidents: 6 }],
}

it('PRB-33 à PRB-35 : cause racine, récurrences en alerte, problèmes aux incidents les plus nombreux', () => {
  render(<MemoryRouter><ProblemsTab data={data} /></MemoryRouter>)
  expect(screen.getByText('Problems closed with a root cause')).toBeTruthy()
  expect(screen.getByText('To review: the fix does not hold')).toBeTruthy()
  expect(screen.getByRole('link', { name: 'PRB-2026-0004' }).getAttribute('href')).toBe('/problems/4')
  expect(problemsCsv(data).map(s => s.title)).toContain('Problems with the most incidents')
})
