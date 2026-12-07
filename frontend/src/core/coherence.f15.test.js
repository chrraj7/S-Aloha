import { expect, it } from 'vitest'
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'

// Constats 87, 91 et 93 de l'audit du 2026-11-30 : un statut s'affiche par StatusBadge, une couleur
// par les jetons et les classes, une date par les fonctions de `core/fields`. Ce test parcourt les
// sources de l'interface, tests exceptés.
const ROOT = join(__dirname, '..')
const files = (dir) => readdirSync(dir).flatMap(name => {
  const path = join(dir, name)
  return statSync(path).isDirectory() ? files(path) : /\.jsx?$/.test(name) && !/\.test\.jsx?$/.test(name) ? [path] : []
})
const sources = files(ROOT).map(path => ({ path: relative(ROOT, path), text: readFileSync(path, 'utf8') }))
const offending = (re, allowed = []) => sources.filter(s => !allowed.includes(s.path) && re.test(s.text)).map(s => s.path)

it('constat 91 : aucun style en ligne ne passe par l’alias historique --navy', () => {
  expect(offending(/var\(--navy\)/)).toEqual([])
})

it('constat 93 : une date affichée passe par core/fields, jamais par toLocaleDateString en ligne', () => {
  // `exportCsv.js` écrit les dates du fichier exporté, au format qu'Excel relit.
  expect(offending(/toLocale(Date|Time)String\(/, ['core/fields.js'])).toEqual([])
})

it('ORG-12, ORG-14 : ni jour en UTC ni heure du poste hors de core/fields (le fuseau de l’organisation y vit)', () => {
  expect(offending(/new Date\(\)\.toISOString\(\)\.slice\(0, 10\)/)).toEqual([])
  expect(offending(/\.(getHours|getDate|getDay|getMonth|getFullYear|getMinutes)\(\)|\.setHours\(|toDateString\(/)).toEqual([])
})

it('constat 87 : aucun badge de statut tiré de son libellé', () => {
  expect(offending(/className=\{'badge ' \+ badge\(/)).toEqual([])
})
