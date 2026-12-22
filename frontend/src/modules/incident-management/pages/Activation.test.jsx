import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'

const activate = vi.fn(() => Promise.resolve({ id: 31, reference: 'EXE-2027-0031' }))
let manager = true
vi.mock('../../../api', () => ({ api: { exercises: { activate: (...a) => activate(...a) } }, getUser: () => ({ username: 'lova.rabe', role: 'Manager' }) }))
vi.mock('../../../core/useManagerOn', () => ({ default: () => manager }))

import { Activation } from './IncidentDetail'

afterEach(() => { cleanup(); activate.mockClear(); manager = true })
const incident = (extra = {}) => ({ id: 9, perimeterId: 2, reference: 'INC-2027-0009', isMajor: true, status: 'En cours', ...extra })
const Where = () => { const l = useLocation(); return <output>{l.pathname + l.search}</output> }
const wrap = i => render(<MemoryRouter><Routes><Route path="*" element={<><Activation incident={i} /><Where /></>} /></Routes></MemoryRouter>)

it('SCM-16 : devant un incident majeur, un gestionnaire ouvre une activation réelle, qui s\'ouvre sur sa conduite', async () => {
  wrap(incident())
  fireEvent.click(screen.getByRole('button', { name: 'Ouvrir une activation réelle' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Ouvrir l’activation' }))
  await waitFor(() => expect(activate).toHaveBeenCalledWith(9))
  await waitFor(() => expect(screen.getByRole('status').textContent).toBe('/continuity/exercises/31?tab=conduite'))
})

it('SCM-16 : le refus de l\'API se lit (une activation déjà en cours)', async () => {
  activate.mockImplementationOnce(() => Promise.reject(new Error('INC-2027-0009 a déjà une activation réelle En cours.')))
  wrap(incident())
  fireEvent.click(screen.getByRole('button', { name: 'Ouvrir une activation réelle' }))
  fireEvent.click(await screen.findByRole('button', { name: 'Ouvrir l’activation' }))
  expect((await screen.findByRole('alert')).textContent).toBe('INC-2027-0009 a déjà une activation réelle En cours.')
})

it('SCM-16 : rien n\'est offert pour un incident ordinaire, résolu, ou à qui n\'est pas gestionnaire du périmètre', () => {
  wrap(incident({ isMajor: false }))
  expect(screen.queryByRole('button', { name: 'Ouvrir une activation réelle' })).toBeNull()
  cleanup()
  wrap(incident({ status: 'Résolu' }))
  expect(screen.queryByRole('button', { name: 'Ouvrir une activation réelle' })).toBeNull()
  cleanup()
  manager = false
  wrap(incident())
  expect(screen.queryByRole('button', { name: 'Ouvrir une activation réelle' })).toBeNull()
})
