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

// F15, étape 2b : les relances de l'équipe tiennent en un tableau, une ligne par motif ; « Voir les N » déplie la liste.
const deplier = motif => fireEvent.click(within(screen.getByText(motif, { selector: 'th' }).closest('tr')).getByRole('button'))

describe('Console : projets et demandes en retard (PRJ-34, REQ-30)', () => {
  it('montre projets à valider, projets et demandes à relancer, mes projets à relancer', async () => {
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

describe('Console : changements à relancer (CHG-30, CHG-31), déclarations réglementaires (DRG-11)', () => {
  it('montre les changements à relancer du responsable et de l’équipe, et les échéances légales en Urgent', async () => {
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

describe('Console : CI à vérifier (CFG-15)', () => {
  it('montre mes CI à vérifier dans Mon travail et ceux des périmètres gérés dans Relances, compteurs compris', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('My CIs to verify')).toBeTruthy()
    expect(screen.getByText('Dernière vérification: 02/10/2025')).toBeTruthy()
    expect(screen.getByText('CIs to verify')).toBeTruthy()
    deplier('CIs to verify')
    expect(screen.getByText('Dernière vérification: 15/09/2025')).toBeTruthy()
    // Relances : demandes, projets, changements, CI à vérifier et SLA expirant ; Mon travail : 1 dossier, 1 projet, 1 changement, 1 CI.
    const tile = label => screen.getByText(label, { selector: '.c-tile-l' }).parentElement.querySelector('.c-tile-n').textContent
    expect(tile('Follow-ups')).toBe('5')
    expect(tile('Mon travail')).toBe('4')
  })
})

describe('Console : SLA expirant (SLM-24)', () => {
  it('montre dans Relances les SLA dont la fin de validité approche', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    expect(await screen.findByText('Expiring SLAs')).toBeTruthy()
    deplier('Expiring SLAs')
    expect(screen.getByText('SLA Paie')).toBeTruthy()
    expect(screen.getByText('Expires on 12/12/2026')).toBeTruthy()
  })
})

describe('Console : lien « À suivre » sous les tuiles (audit de design, A31)', () => {
  it('ne montre pas le lien quand le groupe est vide', async () => {
    render(<MemoryRouter><Console /></MemoryRouter>)
    await screen.findByText('Projects to follow up')
    expect(screen.queryByRole('link', { name: /^To follow up/ })).toBeNull()
  })
  it('mène au groupe « À suivre » avec son nombre, sans tuile de plus', async () => {
    const before = data.myProblems
    data.myProblems = [{ id: 1, reference: 'PRB-2026-0001', title: 'Lenteurs du lundi', status: 'Under analysis' }]
    try {
      render(<MemoryRouter><Console /></MemoryRouter>)
      const link = await screen.findByRole('link', { name: 'To follow up (1)' })
      expect(link.getAttribute('href')).toBe('#suivi')
      expect(document.getElementById('suivi')).toBeTruthy()
      expect(document.querySelectorAll('.c-tiles .c-tile')).toHaveLength(4)
      // Une ligne coupée garde son titre entier en infobulle (A30).
      expect(screen.getByText('Lenteurs du lundi').getAttribute('title')).toBe('Lenteurs du lundi')
    } finally { data.myProblems = before }
  })
})
