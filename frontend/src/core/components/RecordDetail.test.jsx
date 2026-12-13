import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import RecordDetail, { tabSlug } from './RecordDetail'
import { assessmentConfig } from '../../modules/compliance-assessment/config'

vi.mock('../../api', () => ({
  getUser: () => ({ username: 'u', displayName: 'U', role: 'Admin' }),
  api: { links: { list: () => Promise.resolve([]) } }
}))

const config = {
  title: 'Changes', basePath: '/changes', linkType: 'change', fields: [],
  statuses: [{ value: 'New' }],
  api: { get: () => Promise.resolve({ id: 7, reference: 'CHG-2026-0007', title: 'Test', status: 'New',
    createdByDisplayName: 'U', createdAt: '2026-10-07T08:00:00Z' }) }
}

afterEach(cleanup)

// docs/reference/frontend.md § Target navigation — shared tabs of the records.
it('orders the tabs: Information, practice-specific, Links, Comments, Attachments, History', async () => {
  render(
    <MemoryRouter initialEntries={['/changes/7']}>
      <Routes><Route path="/changes/:id" element={
        <RecordDetail config={config} tab={{ label: 'Conflicts', render: () => <p>conflits</p> }} />} /></Routes>
    </MemoryRouter>
  )
  const tabs = (await screen.findAllByRole('tab')).map((t) => t.textContent)
  expect(tabs).toEqual(['Information', 'Conflicts', 'Links', 'Comments', 'Attachments', 'History'])
})


// Issue #478: the back link of an assessment carries the title "Assessments".
it('shows "Assessments" in the back link of the assessments', async () => {
  const config = {
    ...assessmentConfig,
    fields: [],
    api: {
      get: () => Promise.resolve({
        id: 7,
        reference: 'EVAL-2026-0007',
        title: 'Test',
        status: 'Draft',
        createdByDisplayName: 'U',
        createdAt: '2026-10-07T08:00:00Z',
      }),
    },
  }

  render(
    <MemoryRouter initialEntries={['/assessments/7']}>
      <Routes>
        <Route path="/assessments/:id" element={<RecordDetail config={config} />} />
      </Routes>
    </MemoryRouter>
  )

  expect(await screen.findByRole('link', { name: '← Assessments' })).toBeTruthy()
})

// Design audit of 2026-12-11, A24: the open tab of a record lives in the address.
function Where() { const l = useLocation(); return <output data-testid="where">{l.pathname + l.search}</output> }
const open = (url, extra = {}) => render(
  <MemoryRouter initialEntries={[url]}>
    <Routes><Route path="/changes/:id" element={<>
      <RecordDetail config={{ ...config, ...extra }} tab={{ label: 'Pièces à part', render: () => <p>contenu propre</p> }} /><Where /></>} /></Routes>
  </MemoryRouter>)

it('opens the tab named in the address, and writes into the address the tab one chooses', async () => {
  open('/changes/7?tab=pieces-a-part')
  expect((await screen.findByRole('tab', { name: 'Pièces à part' })).getAttribute('aria-selected')).toBe('true')
  expect(screen.getByText('contenu propre')).toBeTruthy()
  fireEvent.click(screen.getByRole('tab', { name: 'Links' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/changes/7?tab=links'))
  // The default tab is not written; an unknown name brings back to it.
  fireEvent.click(screen.getByRole('tab', { name: 'Information' }))
  await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/changes/7'))
  cleanup()
  open('/changes/7?tab=inconnu')
  expect((await screen.findByRole('tab', { name: 'Information' })).getAttribute('aria-selected')).toBe('true')
  expect(tabSlug('Attachments')).toBe('attachments')
})

// A14: a pressing mention leaves the grey of the header; the others stay plain mentions.
it('turns a header mention that carries a tone into a badge', async () => {
  open('/changes/7', { meta: () => ['Authorised by U', { text: 'Late: échéance passed', tone: 'bad' }] })
  const late = await screen.findByText('Late: échéance passed')
  expect(late.className).toBe('badge t-bad')
  expect(screen.getByText('Authorised by U').className).toBe('meta-item')
  expect(late.closest('p').className).toBe('page-sub record-sub')
})
