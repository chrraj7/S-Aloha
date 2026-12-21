import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Console from './Console'

const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const data = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [], myAssignments: [],
  myContinuity: [item('exercise', 4, 'EXE-2026-0004', 'Bascule du site', 'Étape à faire : Restaurer la base'),
    item('ci', 6, 'CI-2026-0006', 'srv-paie', 'Durée de reconstruction : 6 h mesurées, à revoir')],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [], decisions: [], reviewsDue: [],
    continuityUrgent: [item('exercise', 4, 'EXE-2026-0004', 'Bascule du site', 'Opération en cours : Paie dépassé')],
    continuityFollowUps: [item('service', 2, 'SVC-2026-0002', 'Paie', 'À exercer : aucune Reprise depuis 12 mois'),
      item('continuity-programme', 1, 'Siège', 'Aucun exercice de crise réalisé depuis 12 mois', 'Crise à exercer')]
  }
}
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef', role: 'Manager' }),
  api: { console: { get: () => Promise.resolve(data) } }
}))
vi.mock('../usePerimeters', () => ({ default: () => [] }))

afterEach(cleanup)

describe('Console : continuité (SCM-21, SCM-22, SCM-25, SCM-37)', () => {
  it('range les opérations en Urgent, ce qui me revient dans Mon travail, la couverture dans Relances', async () => {
    render(<MemoryRouter><Routes><Route path="/" element={<Console />} /><Route path="/continuity/programme" element={<p>Programme annuel</p>} /></Routes></MemoryRouter>)
    expect(await screen.findByText('Continuité : opérations en cours')).toBeTruthy()
    expect(screen.getByText('Opération en cours : Paie dépassé')).toBeTruthy()
    expect(screen.getByText('Continuité : ce qui me revient')).toBeTruthy()
    expect(screen.getByText('Étape à faire : Restaurer la base')).toBeTruthy()
    expect(screen.getByText('Durée de reconstruction : 6 h mesurées, à revoir')).toBeTruthy()
    const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement.querySelector('.c-tile-n').textContent
    expect(tile('Urgent')).toBe('1')
    expect(tile('Relances')).toBe('2')
    expect(tile('Mon travail')).toBe('2')
    fireEvent.click(within(screen.getByText('Continuité à relancer', { selector: 'th' }).closest('tr')).getByRole('button'))
    expect(screen.getByText('À exercer : aucune Reprise depuis 12 mois')).toBeTruthy()
    // Un périmètre sans exercice de crise n'a pas de fiche : sa ligne mène au programme annuel.
    fireEvent.click(screen.getByText('Aucun exercice de crise réalisé depuis 12 mois'))
    expect(await screen.findByText('Programme annuel')).toBeTruthy()
  })
})
