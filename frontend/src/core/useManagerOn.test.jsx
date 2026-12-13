import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import Attachments from './components/Attachments'
import { Lifecycle } from '../modules/knowledge-management/pages/ArticleDetail'
import { FollowUp } from '../modules/continual-improvement/pages/ImprovementDetail'
import { Verification } from '../modules/service-configuration-management/pages/ConfigurationItemDetail'
import { BusinessCase } from '../modules/project-management/components/Overview'

let role = 'User'
let perimeters = []
vi.mock('../api', () => ({
  getUser: () => ({ username: 'lova', displayName: 'Lova', role }),
  api: {
    knowledge: { usage: () => Promise.resolve(null) },
    attachments: {
      list: () => Promise.resolve({ enabled: true, maxFileMb: 1, extensions: ['.pdf'], items: [
        { id: 2, fileName: 'capture.pdf', contentType: 'application/pdf', size: 10, createdBy: 'autre',
          createdByDisplayName: 'Other', createdAt: '2026-10-23T09:00:00Z' }] }),
      contentUrl: id => `/api/attachments/${id}/content`
    }
  }
}))
vi.mock('./usePerimeters', () => ({ default: () => perimeters, perimeterName: () => '' }))

afterEach(() => { cleanup(); role = 'User'; perimeters = [] })

// PER-06 (ADR-0014 D4): like the API's `IsManager`, the manager decisions on a record
// follow the role on the record's perimeter, not the AD role. Owner: someone else.
const SIEGE = 1
const MANAGER_SIEGE = { role: 'User', perimeters: [{ id: SIEGE, name: 'Siège', role: 'Manager' }] }
const USER_SIEGE = { role: 'Manager', perimeters: [{ id: SIEGE, name: 'Siège', role: 'User' }] }
const as = ({ role: r, perimeters: p }) => { role = r; perimeters = p }
const owner = { perimeterId: SIEGE, ownerType: 'User', ownerId: 'autre' }

describe('Manager decisions on a record (PER-06)', () => {
  it.each([
    ['User AD, Manager du Siège', MANAGER_SIEGE, true],
    ['Manager AD, User du Siège', USER_SIEGE, false],
  ])('%s', async (_, who, manager) => {
    as(who)
    render(<Lifecycle article={{ id: 3, status: 'Published', reviewDate: '2027-01-01', ...owner }} onSaved={() => {}} />)
    expect(!!screen.queryByText("Confirm the article")).toBe(manager)
    cleanup()
    // KB-21: the submission is shown to someone who does not manage the perimeter.
    render(<Lifecycle article={{ id: 4, status: 'Draft', ...owner }} onSaved={() => {}} />)
    expect(!!screen.queryByText('Submit for publication')).toBe(!manager)
    cleanup()

    render(<MemoryRouter><FollowUp improvement={{ id: 5, status: 'Completed', followUpDate: '2026-01-01', ...owner }}
      onDone={() => {}} /></MemoryRouter>)
    expect(!!screen.queryByText('The outcome holds')).toBe(manager)
    cleanup()

    render(<Verification ci={{ id: 6, ...owner }} onSaved={() => {}} />)
    expect(!!screen.queryByText('Attest that the record is accurate')).toBe(manager)
    cleanup()

    render(<Attachments type="incident" id={7} perimeterId={SIEGE} />)
    await screen.findByText('capture.pdf')
    expect(!!screen.queryByText('Remove')).toBe(manager)
    cleanup()

    // PRJ-04: project manager or manager of the project's perimeter (#268).
    render(<BusinessCase project={{ id: 8, status: 'In progress', components: 'business-case', ...owner }} onChanged={() => {}} />)
    expect(!!screen.queryByText('Save')).toBe(manager)
    expect(!!screen.queryByText(/Read-only/)).toBe(!manager)
  })

  it('PRJ-04: the project manager keeps control without being a manager', () => {
    as({ role: 'User', perimeters: [{ id: SIEGE, name: 'Siège', role: 'User' }] })
    render(<BusinessCase project={{ id: 8, status: 'In progress', components: 'business-case', perimeterId: SIEGE,
      ownerType: 'User', ownerId: 'Lova' }} onChanged={() => {}} />)
    expect(screen.getByText('Save')).toBeTruthy()
  })

  it('list not loaded: the AD role as a fallback', () => {
    as({ role: 'Manager', perimeters: [] })
    render(<Verification ci={{ id: 6, ...owner }} onSaved={() => {}} />)
    expect(screen.getByText('Attest that the record is accurate')).toBeTruthy()
  })
})
