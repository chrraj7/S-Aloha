import React from 'react'
import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'

const source = { publisher: 'ANSSI', title: 'Préparer la remédiation', collection: 'Cyberattaques et remédiation', version: 'version 1.0, janvier 2026',
  licence: 'Licence Ouverte / Open Licence 2.0 (Etalab)', url: 'https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber', notice: 'Cette reprise n\'engage pas l\'ANSSI.' }
const points = [
  { id: 21, position: 21, reference: 'VIII.c', theme: 'Les moyens d\'accès', title: 'Cas des identifiants « bris de glace »', description: '', origin: 'Guide de l\'ANSSI', sensitive: true, active: true },
  { id: 22, position: 22, reference: 'IX.a', theme: 'Les indispensables techniques', title: 'Médias d\'installation', description: 'Dans l\'armoire forte.', origin: 'Guide de l\'ANSSI', sensitive: false, active: true },
]
const preparationPoints = vi.fn(() => Promise.resolve({ source, points }))
const savePreparationPoints = vi.fn(([p]) => Promise.resolve({ source,
  points: p.id ? points.map(x => x.id === p.id ? { ...x, ...p } : x) : [...points, { id: 28, position: 28, origin: 'Organisation', sensitive: false, active: true, ...p }] }))
vi.mock('../../../api', () => ({ api: { continuity: { preparationPoints: (...a) => preparationPoints(...a), savePreparationPoints: (...a) => savePreparationPoints(...a) } } }))

import PreparationPointsSettings from './PreparationPointsSettings'

afterEach(() => { cleanup(); preparationPoints.mockClear(); savePreparationPoints.mockClear() })

it('SCM-40 : les points du guide, leur source nommée, et ce que l\'Admin en règle', async () => {
  render(<PreparationPointsSettings />)
  expect(await screen.findByText('Médias d\'installation')).toBeTruthy()
  expect(screen.getByText('Dans l\'armoire forte.')).toBeTruthy()
  // L'attribution : l'éditeur, le titre du guide en lien, sa version, sa licence, et la réserve.
  expect(screen.getByRole('link', { name: 'Préparer la remédiation' }).getAttribute('href')).toBe(source.url)
  expect(screen.getByText(/version 1\.0, janvier 2026, sous Licence Ouverte/)).toBeTruthy()
  expect(screen.getByText(/n'engage pas l'ANSSI/)).toBeTruthy()
  expect(screen.getByLabelText('Cas des identifiants « bris de glace » : sensible').checked).toBe(true)

  // Désactiver un point, d'une case.
  fireEvent.click(screen.getByLabelText('Médias d\'installation : actif'))
  await waitFor(() => expect(savePreparationPoints).toHaveBeenCalledWith([{ id: 22, active: false }]))
  expect(await screen.findByText('Point désactivé : il garde ses états.')).toBeTruthy()
})

it('SCM-40 : renommer un point et en ajouter un ; le refus de l\'API se lit', async () => {
  render(<PreparationPointsSettings />)
  fireEvent.click(await screen.findByRole('button', { name: 'Modifier Médias d\'installation' }))
  const form = screen.getByRole('form', { name: 'Modifier le point' })
  expect(within(form).getByText(/ne porte plus la mention de l’ANSSI/)).toBeTruthy()
  fireEvent.change(within(form).getByLabelText('Intitulé'), { target: { value: 'Supports d\'installation' } })
  fireEvent.click(within(form).getByRole('button', { name: 'Enregistrer le point' }))
  await waitFor(() => expect(savePreparationPoints).toHaveBeenCalledWith([{ id: 22, reference: 'IX.a', theme: 'Les indispensables techniques',
    title: 'Supports d\'installation', description: 'Dans l\'armoire forte.' }]))
  expect(await screen.findByText('Point enregistré.')).toBeTruthy()

  fireEvent.click(screen.getByRole('button', { name: 'Ajouter un point' }))
  const add = screen.getByRole('form', { name: 'Ajouter un point' })
  fireEvent.change(within(add).getByLabelText('Thème'), { target: { value: 'Chez nous' } })
  fireEvent.change(within(add).getByLabelText('Intitulé'), { target: { value: 'Groupe électrogène' } })
  fireEvent.click(within(add).getByRole('button', { name: 'Ajouter le point' }))
  expect(await screen.findByText('Point ajouté.')).toBeTruthy()
  expect(screen.getByText('Groupe électrogène')).toBeTruthy()

  savePreparationPoints.mockImplementationOnce(() => Promise.reject(new Error('Un point de préparation porte un thème et un intitulé.')))
  fireEvent.click(screen.getByLabelText('Groupe électrogène : sensible'))
  expect((await screen.findByRole('alert')).textContent).toBe('Un point de préparation porte un thème et un intitulé.')
})
