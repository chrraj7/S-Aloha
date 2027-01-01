import { describe, expect, it } from 'vitest'
import { capacityIndex, heatTone, highUnderThreePreset, minimalPathToTarget } from './capacityHelpers'

const sample = [
  { id: 1, criticality: 'Élevée', level: 1, rtoHours: 4 },
  { id: 2, criticality: 'Moyenne', level: 2, rtoHours: 8 },
  { id: 3, criticality: 'Faible', level: 0, rtoHours: 24 },
]

describe('capacityHelpers — calculs d’aide au pilotage (SCM-34 à SCM-36)', () => {
  it('calcule l’indice pondéré comme le serveur (poids 3, 2, 1) et rend null sans service', () => {
    expect(capacityIndex([])).toBeNull()
    // (3*1 + 2*2 + 1*0) / (5*(3+2+1)) = 7/30 = 23,33 % → 23
    expect(capacityIndex(sample)).toBe(23)
    expect(capacityIndex(sample, { 1: 3 })).toBe(43)
  })

  it('calcule le chemin minimal vers un objectif en priorisant la criticité la plus élevée', () => {
    const plan = minimalPathToTarget(sample, 45)
    // Paie (poids 3, +10 par niveau) monte de 1 à 4 : (3*4 + 2*2 + 0)/30 = 53 ≥ 45
    expect(plan).toEqual({ 1: 4 })
    expect(capacityIndex(sample, plan)).toBeGreaterThanOrEqual(45)
    expect(minimalPathToTarget(sample, 20)).toEqual({})
  })

  it('propose +1 niveau sur les seuls services de criticité Élevée sous le niveau 3', () => {
    const more = [
      ...sample,
      { id: 4, criticality: 'Élevée', level: 2, rtoHours: 2 },
      { id: 5, criticality: 'Élevée', level: 3, rtoHours: 2 },
    ]
    expect(highUnderThreePreset(more)).toEqual({ 1: 2, 4: 3 })
  })

  it('attribue la teinte de risque cohérente à chaque cellule de la matrice', () => {
    expect(heatTone('Élevée', 0, 0)).toBe('is-zero')
    expect(heatTone('Élevée', 2, 1)).toBe('is-bad')
    expect(heatTone('Moyenne', 1, 2)).toBe('is-bad')
    expect(heatTone('Faible', 2, 1)).toBe('is-wait')
    expect(heatTone('Élevée', 3, 1)).toBe('is-progress')
    expect(heatTone('Élevée', 4, 1)).toBe('is-done')
  })
})
