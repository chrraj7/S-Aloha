import React from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { tabsFor } from '../pages/ProjectDetail'
import { projectConfig } from '../config'
import { Board } from './Agile'
import BurndownChart from './BurndownChart'
import { Phases } from './Registers'

const update = vi.fn(() => Promise.resolve({}))
vi.mock('../../../api', () => ({
  getUser: () => ({ username: 'tiana.ravelo', displayName: 'Tiana', role: 'User' }),
  api: { projects: { parts: (id, segment) => ({
    list: () => Promise.resolve(segment === 'sprints'
      ? [{ id: 1, name: 'S1', status: 'Active' }]
      : [{ id: 7, title: 'Connexion SSO', type: 'User story', points: 5, rank: 1, sprintId: 1, status: 'To do',
          description: '', acceptanceCriteria: '', assigneeId: null, assigneeDisplayName: null },
         { id: 8, title: 'Hors sprint', type: 'Task', points: 2, rank: 2, sprintId: null, status: 'To do',
          description: '', acceptanceCriteria: '', assigneeId: null, assigneeDisplayName: null }]),
    update: (...a) => update(...a),
  }) } },
}))

afterEach(() => { cleanup(); update.mockClear() })

const labels = (components) => tabsFor({ components }).map(t => t.label)

describe('Tabs according to the components (PRJ-03)', () => {
  it('each method has its tabs', () => {
    expect(labels('backlog,sprints,board,burndown')).toEqual(['Backlog', 'Sprints and burndown', 'Board'])
    expect(labels('backlog,board')).toEqual(['Backlog', 'Board'])
    // The record's preferred tabs (finding 58) are those the record has: a label left in French no longer opened the board.
    expect([].concat(projectConfig.defaultTab).sort()).toEqual(labels('board,backlog').sort())
    expect(labels('phases,milestones,deliverables')).toEqual(['Phases', 'Milestones', 'Deliverables'])
    expect(labels('stages,business-case,risks,issues,tolerances')).toEqual(['Steps', 'Business case', 'Risks', 'Project issues'])
  })
  it('a hybrid project combines the tabs of its components', () => {
    expect(labels('sprints,phases,risks,tolerances')).toEqual(['Phases', 'Sprints', 'Tolerances', 'Risks'])
  })
})

describe('Tableau', () => {
  it('Scrum: shows the active sprint, and moving a card sends back the whole item', async () => {
    render(<Board project={{ id: 3, status: 'In progress', components: 'backlog,sprints,board' }} />)
    expect(await screen.findByText('Board — S1')).toBeTruthy()
    expect(screen.queryByText('Hors sprint')).toBeNull()
    fireEvent.change(screen.getByLabelText('Status of Connexion SSO'), { target: { value: 'In progress' } })
    await waitFor(() => expect(update).toHaveBeenCalled())
    const [id, dto] = update.mock.calls[0]
    expect(id).toBe(7)
    expect(dto).toMatchObject({ title: 'Connexion SSO', points: 5, sprintId: 1, status: 'In progress' })
  })
  it('closed project: the cards no longer move', async () => {
    render(<Board project={{ id: 3, status: 'Closed', components: 'backlog,board' }} />)
    expect((await screen.findByLabelText('Status of Connexion SSO')).disabled).toBe(true)
  })
})

describe('Management stages (PRJ-21)', () => {
  const project = (status) => ({ id: 3, status, components: 'stages', ownerType: 'User', ownerId: 'tiana.ravelo' })
  it('the project manager validates the end of the current stage', async () => {
    render(<Phases project={project('In progress')} stages />)
    expect(await screen.findAllByText('Approve the end of stage')).toHaveLength(1)
  })
  it.each(['Closed', 'Abandoned'])('project %s: the end of stage can no longer be validated (PRJ-07)', async (status) => {
    render(<Phases project={project(status)} stages />)
    await screen.findByText('Management stages (2)')
    expect(screen.queryByText('Validate la fin d\'étape')).toBeNull()
  })
})

describe('Burndown (PRJ-13)', () => {
  const data = { total: 8, days: [
    { date: '2026-10-10T00:00:00Z', ideal: 8, remaining: 8 },
    { date: '2026-10-11T00:00:00Z', ideal: 4, remaining: 3 },
    { date: '2026-10-12T00:00:00Z', ideal: 0, remaining: null },
  ] }
  it('has a legend, an end label and a table view', () => {
    render(<BurndownChart data={data} sprintName="S1" />)
    expect(screen.getByText('Remaining points')).toBeTruthy()
    expect(screen.getByText('Ideal')).toBeTruthy()
    expect(screen.getByText('3 pts')).toBeTruthy()          // direct label on the last known day
    fireEvent.click(screen.getByText('See the data'))
    expect(screen.getAllByRole('row')).toHaveLength(4)     // header + 3 days
    expect(screen.getByText('—')).toBeTruthy()             // upcoming day without an actual value
  })
})
