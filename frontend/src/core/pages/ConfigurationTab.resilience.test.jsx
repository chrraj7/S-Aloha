import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ConfigurationTab, { configurationCsv } from './reporting/ConfigurationTab'

afterEach(cleanup)

const base = {
  kpis: { cis: 4, applications: 1, hardware: 3, portfolioCoverage: 100, supportPassed: 0, supportNear: 0, accuracy: 50, accuracyMeasured: 4, orphans: 0 },
  byType: [], byEnvironment: [], byStatus: [], byCriticality: [], support: [], obsolete: [], topIncidentCis: [], orphanCis: [], staging: null,
}

it('CAR-20 : les indicateurs de la résilience, pour les gestionnaires, et leur export', () => {
  const data = { ...base, resilience: { services: 2, mapped: 50, withTargets: 100, exceedingRto: 1, critical: 3, criticalComplete: 33.3, components: 4, testsUpToDate: 25 } }
  render(<MemoryRouter><ConfigurationTab data={data} /></MemoryRouter>)
  expect(screen.getByText('Résilience')).toBeTruthy()
  expect(screen.getByText('Services dont la reconstruction dépasse le RTO')).toBeTruthy()
  expect(screen.getByText('Alerte : continuité (NIS 2)')).toBeTruthy()
  expect(screen.getByRole('link', { name: '3 composant(s) critique(s)' }).getAttribute('href')).toBe('/configuration/resilience?tab=critical')
  const rows = configurationCsv(data)[0].rows.map(r => r[0])
  expect(rows).toContain('Tests de restauration à jour (%)')
})

it('CAR-20 : sans gestion d’un périmètre, pas de section Résilience', () => {
  render(<MemoryRouter><ConfigurationTab data={{ ...base, resilience: null }} /></MemoryRouter>)
  expect(screen.queryByText('Résilience')).toBeNull()
  expect(configurationCsv({ ...base, resilience: null })[0].rows.map(r => r[0])).not.toContain('Composants critiques')
})
