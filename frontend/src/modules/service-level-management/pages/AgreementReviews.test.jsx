import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { AgreementCompliance, AgreementReviews } from './AgreementDetail'

const { review, state } = vi.hoisted(() => ({
  review: vi.fn(() => Promise.resolve({})),
  state: { role: 'Manager' },
}))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'lova.rabe', role: state.role }),
  api: {
    agreements: {
      review: (...a) => review(...a),
      compliance: () => Promise.resolve({
        complianceTarget: 90,
        availabilityTarget: 99,
        months: [
          {
            period: '2026-08', total: 4, onTime: 4, percent: 100, target: 90, met: true,
            byPriority: [{ priority: 'P3', total: 4, onTime: 4, percent: 100 }],
            availability: { percent: 99.5, met: true, downtimeHours: 0.5, majorIncidents: 0 },
          },
          {
            period: '2026-09', total: 3, onTime: 1, percent: 33.3, target: 90, met: false,
            byPriority: [{ priority: 'P4', total: 3, onTime: 1, percent: 33.3 }],
            availability: { percent: 97.2, met: false, downtimeHours: 2.1, majorIncidents: 1 },
          },
          {
            period: '2026-10', total: 0, onTime: 0, percent: null, target: 90, met: null,
            byPriority: [],
            availability: null,
          },
        ],
      }),
    },
    perimeters: { mine: () => Promise.resolve([]) },
  },
}))
vi.mock('../../../core/usePerimeters', () => ({ default: () => [] }))

const agreement = {
  id: 4, perimeterId: 1, status: 'En vigueur', reviewDate: '2027-10-14T00:00:00Z',
  reviews: [{ id: 1, reviewedAt: '2026-10-14T09:00:00Z', reviewedBy: 'Lova Rabe', nextReviewDate: '2027-10-14T00:00:00Z',
    findings: 'Délais P3 tenus à 92 %', decisions: '' }]
}

afterEach(() => { cleanup(); review.mockClear(); state.role = 'Manager' })

describe('Revues du SLA (SLM-22)', () => {
  it('affiche l\'historique et enregistre une revue', async () => {
    const onSaved = vi.fn()
    render(<AgreementReviews agreement={agreement} onSaved={onSaved} />)
    expect(screen.getByText(/Délais P3 tenus à 92 %/)).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Décisions'), { target: { value: 'Renforcer l\'astreinte' } })
    fireEvent.click(screen.getByText('Enregistrer la revue'))
    await waitFor(() => expect(onSaved).toHaveBeenCalled())
    expect(review).toHaveBeenCalledWith(4, { findings: '', decisions: 'Renforcer l\'astreinte', nextReviewDate: null })
  })

  it('un utilisateur voit les revues sans pouvoir en enregistrer', () => {
    state.role = 'User'
    render(<AgreementReviews agreement={agreement} onSaved={() => {}} />)
    expect(screen.getByText(/Délais P3 tenus à 92 %/)).toBeTruthy()
    expect(screen.queryByText('Enregistrer la revue')).toBeNull()
  })
})

describe('Respect du SLA (SLM-20, #501)', () => {
  it('écrit « sous la cible » pour le respect et la disponibilité manqués, sans ⚠', async () => {
    render(<AgreementCompliance agreement={agreement} />)
    expect(await screen.findByText(/cible : 90 %/)).toBeTruthy()

    const below = screen.getByText(/33,3 %/).closest('tr')
    expect(within(below).getAllByText('sous la cible')).toHaveLength(2)
    expect(within(below).getByText(/97,2 %/)).toBeTruthy()
    expect(below.textContent).not.toContain('⚠')
    expect(screen.getByText('P4 : 1/3')).toBeTruthy()
  })

  it('un mois tenu n\'affiche pas le badge d\'échec', async () => {
    render(<AgreementCompliance agreement={agreement} />)
    const ok = (await screen.findByText(/100 %/)).closest('tr')
    expect(within(ok).queryByText('sous la cible')).toBeNull()
    expect(ok.textContent).not.toContain('⚠')
  })

  it('une valeur manquante reste un tiret, sans badge', async () => {
    render(<AgreementCompliance agreement={agreement} />)
    await screen.findByText(/cible : 90 %/)
    const unknown = screen.getByText('P4 : 1/3').closest('tbody')
      .querySelectorAll('tr')[0]
    // Le tableau est inversé : octobre (valeurs nulles) est en tête.
    expect(within(unknown).getAllByText('—').length).toBeGreaterThanOrEqual(2)
    expect(within(unknown).queryByText('sous la cible')).toBeNull()
  })
})
