import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Console from './Console'

const item = (type, id, reference, title, status) => ({ type, id, reference, title, status })
const data = {
  role: 'Manager', username: 'chef', myProblems: [], myActions: [], mySlaIncidents: [],
  myAssignments: [item('project', 4, 'PRJ-2026-0004', 'Portail RH', 'In progress')],
  myProjectAlerts: [item('project', 4, 'PRJ-2026-0004', 'Portail RH', '1 jalon(s) late')],
  myChangeFollowUps: [item('change', 9, 'CHG-2026-0009', 'Mise à day du pare-feu', 'Planned end passée sans mise en œuvre')],
  myCisToVerify: [item('ci', 6, 'CI-2026-0006', 'srv-paie', 'Dernière vérification: 02/10/2025')],
  management: {
    toQualify: [], inAnalysisNoRootCause: [], knownErrorsNoAction: [], overdueActions: [], majorIncidents: [], slaIncidents: [],
    decisions: [item('project', 5, 'PRJ-2026-0005', 'Refonte intranet', 'À valider')], reviewsDue: [],
    overdueRequests: [item('request', 2, 'REQ-2026-0002', 'Badge', 'Approved')],
    projectAlerts: [item('project', 4, 'PRJ-2026-0004', 'Portail RH', 'délai hors tolérance')],
    cisToVerify: [item('ci', 7, 'CI-2026-0007', 'sw-coeur', 'Dernière vérification: 15/09/2025')],
    expiringAgreements: [item('agreement', 3, 'SLA-2026-0003', 'SLA Paie', 'Expires on 12/12/2026')],
    changeFollowUps: [item('change', 8, 'CHG-2026-0008', 'Migration DNS', 'Implemented since plus de 2 days ouvrés, sans clôture')],
    regulatory: [item('notification', 3, 'DRG-2026-0003', 'NIS 2 — INC-2026-0040', 'Early warning: 4 h 10 restantes')]
  }
}
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'chef', displayName: 'Chef Project', role: 'Manager' }),
  api: { console: { get: () => Promise.resolve(data) } }
}))
vi.mock('../usePerimeters', () => ({ default: () => [] }))

afterEach(cleanup)

// F15, step 2b: the team's follow-ups fit in one table, one row per motif; "See the N" expands the list.
const deplier = motif => fireEvent.click(within(screen.getByText(motif, { selector: 'th' }).closest('tr')).getByRole('button'))

describe('Console: overdue projects and requests (PRJ-34, REQ-30)', () => {
  it('shows projects to validate, projects and requests to follow up, my projects to follow up', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('Projects to follow up')).toBeTruthy()
    expect(screen.getByText('Overdue requests')).toBeTruthy()
    expect(screen.getByText('My projects to follow up')).toBeTruthy()
    expect(screen.getByText('À valider')).toBeTruthy()
    deplier('Projects to follow up')
    expect(screen.getByText('délai hors tolérance')).toBeTruthy()
    expect(screen.getByText('1 jalon(s) late')).toBeTruthy()
  })
})

describe('Console: changes to follow up (CHG-30, CHG-31), regulatory notifications (DRG-11)', () => {
  it("shows the owner's and the team's changes to follow up, and the legal deadlines in Urgent", async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('My changes to follow up')).toBeTruthy()
    expect(screen.getByText('Planned end passée sans mise en œuvre')).toBeTruthy()
    expect(screen.getByText('Changes to follow up')).toBeTruthy()
    deplier('Changes to follow up')
    expect(screen.getByText('Implemented since plus de 2 days ouvrés, sans clôture')).toBeTruthy()
    expect(screen.getByText('Regulatory notifications')).toBeTruthy()
    expect(screen.getByText('Early warning: 4 h 10 restantes')).toBeTruthy()
  })
})

describe('Console: CIs to verify (CFG-15)', () => {
  it('shows my CIs to verify in My work and those of the managed perimeters in Follow-ups, counters included', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('My CIs to verify')).toBeTruthy()
    expect(screen.getByText('Dernière vérification: 02/10/2025')).toBeTruthy()
    expect(screen.getByText('CIs to verify')).toBeTruthy()
    deplier('CIs to verify')
    expect(screen.getByText('Dernière vérification: 15/09/2025')).toBeTruthy()
    // Follow-ups: requests, projects, changes, CIs to verify and expiring SLAs; My work: 1 case, 1 project, 1 change, 1 CI.
    const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement.querySelector('.c-tile-n').textContent
    expect(tile('Follow-ups')).toBe('5')
    expect(tile('My work')).toBe('4')
  })
})

describe('Console : SLA expirant (SLM-24)', () => {
  it('shows in Follow-ups the SLAs whose end of validity is approaching', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('Expiring SLAs')).toBeTruthy()
    deplier('Expiring SLAs')
    expect(screen.getByText('SLA Paie')).toBeTruthy()
    expect(screen.getByText('Expires on 12/12/2026')).toBeTruthy()
  })
})

describe('Console: "To follow up" link below the tiles (design audit, A31)', () => {
  it('does not show the link when the group is empty', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    await screen.findByText('Projects to follow up')
    expect(screen.queryByRole('link', { name: /^To follow up/ })).toBeNull()
  })
  it('leads to the "To follow up" group with its number, without one more tile', async () => {
    const before = data.myProblems
    data.myProblems = [{ id: 1, reference: 'PRB-2026-0001', title: 'Lenteurs du lundi', status: 'Under analysis' }]
    try {
      render(<MemoryRouter><Console /></MemoryRouter>)
      const link = await screen.findByRole('link', { name: 'To follow up (1)' })
      expect(link.getAttribute('href')).toBe('#suivi')
      expect(document.getElementById('suivi')).toBeTruthy()
      expect(document.querySelectorAll('.c-tiles .c-tile')).toHaveLength(4)
      // A cut row keeps its full title as a tooltip (A30).
      expect(screen.getByText('Lenteurs du lundi').getAttribute('title')).toBe('Lenteurs du lundi')
    } finally { data.myProblems = before }
  })
})
