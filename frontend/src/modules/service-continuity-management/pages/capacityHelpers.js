// Calculs locaux d'aide au pilotage (SCM-34 à SCM-36) : reprennent exactement les poids et l'arrondi du serveur
// (`ReconstructionCapacity.cs`). Toute simulation officielle affichée passe toujours par `api.continuity.simulate`.

export const WEIGHTS = { 'Élevée': 3, Moyenne: 2, Faible: 1 }

/** Indice de capacité de reconstruction (SCM-35) sur un sous-ensemble de services, avec niveaux simulés éventuels. */
export function capacityIndex(services, overrides = {}) {
  if (!services || services.length === 0) return null
  let totalWeight = 0
  let weightedSum = 0
  for (const s of services) {
    const w = WEIGHTS[s.criticality] ?? 1
    const lv = overrides[s.id] != null ? overrides[s.id] : s.level
    totalWeight += w
    weightedSum += w * lv
  }
  if (totalWeight === 0) return null
  return Math.round((100 * weightedSum) / (5 * totalWeight))
}

/**
 * Raccourci « Chemin minimal vers l'objectif » : choisit les plus petits pas prioritaires (criticité décroissante,
 * niveau courant croissant, RTO cible le plus court) jusqu'à atteindre `targetIndex`. Le résultat alimente ensuite
 * l'API de simulation (`POST /api/continuity/capacity/simulation`).
 */
export function minimalPathToTarget(services, targetIndex) {
  if (!services?.length || targetIndex == null) return {}
  const base = capacityIndex(services)
  if (base == null || base >= targetIndex) return {}
  const choices = {}
  const maxSteps = services.length * 5
  for (let step = 0; step < maxSteps; step++) {
    if (capacityIndex(services, choices) >= targetIndex) break
    const candidates = services
      .map(s => ({ s, cur: choices[s.id] != null ? choices[s.id] : s.level }))
      .filter(x => x.cur < 5)
      .sort((a, b) => (WEIGHTS[b.s.criticality] ?? 1) - (WEIGHTS[a.s.criticality] ?? 1)
        || a.cur - b.cur
        || (a.s.rtoHours ?? Number.POSITIVE_INFINITY) - (b.s.rtoHours ?? Number.POSITIVE_INFINITY)
        || a.s.id - b.s.id)
    if (candidates.length === 0) break
    const pick = candidates[0]
    choices[pick.s.id] = pick.cur + 1
  }
  return choices
}

/** Raccourci « +1 niveau sur les services de criticité Élevée sous le niveau 3 ». */
export function highUnderThreePreset(services) {
  const choices = {}
  for (const s of services ?? []) {
    if (s.criticality === 'Élevée' && s.level < 3) choices[s.id] = s.level + 1
  }
  return choices
}

/** Teinte d'une cellule de la matrice Criticité × Niveau selon le niveau de risque opérationnel. */
export function heatTone(criticality, level, count) {
  if (!count) return 'is-zero'
  if (criticality === 'Élevée' && level <= 2) return 'is-bad'
  if (criticality === 'Moyenne' && level <= 1) return 'is-bad'
  if (level <= 2) return 'is-wait'
  if (level === 3) return 'is-progress'
  return 'is-done'
}
