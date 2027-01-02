import React, { useState } from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import Attachments from './Attachments'
import FiveWhys from '../../modules/problem-management/components/FiveWhys'
import FtaTree from '../../modules/problem-management/components/FtaTree'

// #976 (frontend.md § Design) : une suppression ou un retrait dans une rangée d'actions est en contour rouge
// (`btn ghost danger`), jamais au bleu d'une action ordinaire ; l'action d'ajout voisine garde le bleu.
vi.mock('../../api', () => ({
  getUser: () => ({ username: 'agent', role: 'User' }),
  api: { attachments: {
    list: () => Promise.resolve({ enabled: true, maxFileMb: 1, extensions: ['.pdf'], items: [
      { id: 1, fileName: 'rapport.pdf', contentType: 'application/pdf', size: 2048, createdBy: 'agent', createdByDisplayName: 'Agent', createdAt: '2026-10-23T08:00:00Z' }] }),
    upload: () => Promise.resolve({}), remove: () => Promise.resolve(null), contentUrl: id => `/api/attachments/${id}/content` } }
}))
afterEach(cleanup)

const danger = el => el.classList.contains('danger')

it('#976 : « Retirer » une pièce jointe est en contour rouge, « Joindre » reste ordinaire', async () => {
  render(<Attachments type="incident" id={7} />)
  expect(danger(await screen.findByText('Retirer'))).toBe(true)
  expect(danger(screen.getByText('+ Joindre un fichier'))).toBe(false)
})

it('#976 : « − Retirer le dernier » pourquoi est en contour rouge, « + Ajouter un pourquoi » reste ordinaire', () => {
  function Harness() {
    const [data, setData] = useState({ whys: ['a', 'b'] })
    return <FiveWhys data={data} onChange={setData} />
  }
  render(<Harness />)
  expect(danger(screen.getByText('− Retirer le dernier'))).toBe(true)
  expect(danger(screen.getByText('+ Ajouter un pourquoi'))).toBe(false)
})

it('#976 : le retrait « × » d\u2019un nœud de l\u2019arbre des défaillances est en contour rouge, « + cause » reste ordinaire', () => {
  function Harness() {
    const [data, setData] = useState({})
    return <FtaTree data={data} onChange={setData} />
  }
  render(<Harness />)
  fireEvent.click(screen.getByText('+ cause'))
  expect(danger(screen.getByText('×'))).toBe(true)
  expect(screen.getAllByText('+ cause').some(danger)).toBe(false)
})
