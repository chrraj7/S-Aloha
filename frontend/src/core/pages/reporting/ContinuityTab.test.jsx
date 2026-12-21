import React from 'react'
import { afterEach, describe, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ContinuityTab, { continuityCsv } from './ContinuityTab'

const data = {
  index: 62, highIndex: 80, byLevel: [0, 1, 2, 3, 4, 5].map(level => ({ level, name: `Niveau ${level}`, count: level === 4 ? 3 : 0 })),
  year: 2027, planned: 4, realized: 3, programmeRate: 75,
  withTarget: 5, covered: 3, proven: 2, coverageRate: 60,
  validations: 2, validationMedianMinutes: 20, validationMaxMinutes: 120,
  proofs: 2, recoveriesMeasured: 3, rtoHeld: 2, rtoHeldRate: 66.7, marginMedianPercent: 87.5, marginMaxPercent: 150,
  discoveredDependencies: 2, discoveredByProof: [{ id: 4, reference: 'EXE-2027-0004', title: 'Bascule du site', count: 2 }],
  durationsFlagged: 4, durationsRetained: 2, durationsDismissed: 1, durationsReviewedRate: 75,
  closed: 1, feedbackAverageDays: 12, feedbackMaxDays: 12,
  findings: 3, findingsFollowed: 2, findingsFollowedRate: 66.7,
  findingsBySeverity: [{ label: 'Mineur', count: 2, followed: 2 }, { label: 'Majeur', count: 1, followed: 0 }],
  findingsByFollowUp: [{ label: 'Amélioration', count: 1 }, { label: 'Accepté', count: 1 }, { label: 'Sans suite', count: 1 }],
  participantsDesignated: 8, participantsPresent: 6, participationRate: 75, openFindings: 1, lateFollowUps: 0,
  preparationPercent: 46.2, preparationReady: 12, preparationTotal: 26, offlineKitAgeDays: 40,
}
const empty = {
  ...data, byLevel: data.byLevel.map(l => ({ ...l, count: 0 })), index: null, highIndex: null, planned: 0, realized: 0, programmeRate: null, withTarget: 0, covered: 0, proven: 0, coverageRate: null,
  validations: 0, validationMedianMinutes: null, validationMaxMinutes: null, proofs: 0, recoveriesMeasured: 0, rtoHeld: 0, rtoHeldRate: null,
  marginMedianPercent: null, marginMaxPercent: null, discoveredDependencies: 0, discoveredByProof: [], durationsFlagged: 0, durationsRetained: 0,
  durationsDismissed: 0, durationsReviewedRate: null, closed: 0, feedbackAverageDays: null, feedbackMaxDays: null, findings: 0, findingsFollowed: 0,
  findingsFollowedRate: null, findingsBySeverity: [], findingsByFollowUp: [], participantsDesignated: 0, participantsPresent: 0, participationRate: null, openFindings: 0,
  preparationPercent: null, preparationReady: null, preparationTotal: null, offlineKitAgeDays: null,
}

afterEach(cleanup)

describe('Reporting : onglet Continuité (SCM-33)', () => {
  it('montre l’indice, le programme, la couverture, les objectifs tenus et les mesures de la période', () => {
    render(<MemoryRouter><ContinuityTab data={data} /></MemoryRouter>)
    expect(screen.getByText('Indice de capacité de reconstruction')).toBeTruthy()
    expect(screen.getByText('Réalisation du programme 2027')).toBeTruthy()
    expect(screen.getByText('3 sur 4 exercice(s) prévu(s), hors annulés')).toBeTruthy()
    expect(screen.getByText('2 service(s) à exercer')).toBeTruthy()
    expect(screen.getByText('Des reprises ont dépassé leur RTO cible')).toBeTruthy()
    expect(screen.getByText('87,5 % du RTO cible en médiane, 150 % au pire')).toBeTruthy()
    expect(screen.getByText('20 min en médiane, 2 h au pire')).toBeTruthy()
    expect(screen.getByText('3 sur 4 (75 %)')).toBeTruthy()
    expect(screen.getByText('6 sur 8 (75 %)')).toBeTruthy()
    expect(screen.getByText('46,2 % (12 sur 26)')).toBeTruthy()
    expect(screen.getByText('40 j')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'EXE-2027-0004' }).getAttribute('href')).toBe('/continuity/exercises/4')
  })

  it('tient sans exercice ni service', () => {
    render(<MemoryRouter><ContinuityTab data={empty} /></MemoryRouter>)
    expect(screen.getByText('Aucun service En service dans le champ.')).toBeTruthy()
    expect(screen.getByText('Aucun constat sur les exercices réalisés de la période.')).toBeTruthy()
    expect(screen.queryByText('Dépendances découvertes, par épreuve')).toBeNull()
    expect(screen.getByText('Se lit par périmètre : en choisir un.')).toBeTruthy()
  })

  it('exporte chaque indicateur', () => {
    const [kpis, levels] = continuityCsv(data)
    expect(kpis.rows).toContainEqual(['Objectifs de reprise tenus (%)', 66.7])
    expect(kpis.rows).toContainEqual(['Exercices réalisés en 2027', 3])
    expect(levels.rows).toHaveLength(6)
  })
})
