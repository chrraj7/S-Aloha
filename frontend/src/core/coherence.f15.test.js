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

// Audit de design du 2026-12-11, A27 (dette de style) : les alias historiques sont retirés de `:root` ; une taille
// en ligne passe par un jeton ; le nombre de styles en ligne ne remonte plus. Les deux plafonds s'abaissent à
// chaque passe de nettoyage, jamais l'inverse : un style nouveau passe par une classe et les jetons.
it('A27 : aucun alias historique de couleur (--muted, --danger, --line…), ni dans les composants ni dans la feuille de style', () => {
  const alias = /var\(--(ink|muted|line|blue|blue-soft|ok|warn|danger)\)/
  expect(offending(alias)).toEqual([])
  const css = readFileSync(join(ROOT, 'styles.css'), 'utf8')
  expect(alias.test(css)).toBe(false)
  expect(/^\s*--(ink|muted|line|blue|blue-soft|ok|warn|danger):/m.test(css)).toBe(false)
})

it('A27 : dans les feuilles de style, une taille de texte passe par un jeton de l’échelle, jamais par un nombre de pixels', () => {
  const sheets = dir => readdirSync(dir).flatMap(name => {
    const path = join(dir, name)
    return statSync(path).isDirectory() ? sheets(path) : name.endsWith('.css') ? [path] : []
  })
  // Le parcours trouve bien les feuilles : vide, le contrôle passerait sans rien lire.
  expect(sheets(ROOT).map(path => relative(ROOT, path))).toEqual(expect.arrayContaining(['styles.css', 'modules/service-configuration-management/map/map.css']))
  const css = sheets(ROOT).flatMap(path => readFileSync(path, 'utf8').split('\n')
    .filter(l => !l.trim().startsWith('--fs-')).map(l => ({ path: relative(ROOT, path), l })))
  expect(css.filter(({ l }) => /font-size:\s*[\d.]+px/.test(l)).map(({ path, l }) => `${path} : ${l.trim()}`)).toEqual([])
})

it('A27 : une taille de texte en ligne passe par un jeton, jamais par un nombre de pixels', () => {
  expect(offending(/fontSize: (\d|'\d+(\.\d+)?px')/)).toEqual([])
})

const INLINE_TOTAL = 15 // 12e passe du 2026-12-12 : 15 mesurés (389 à la 1re), tous calculés
const INLINE_PER_FILE = 3 // le fichier le plus chargé après la 12e passe
it('A27 : un style en ligne ne porte qu’une valeur calculée (largeur d’une barre, retrait selon la profondeur…)', () => {
  // Que des littéraux (`style={{ marginTop: 16 }}`, `style={{ color: 'var(--x)' }}`) : c'est une classe. Lu paire par
  // paire, sans quantificateurs imbriqués (une seule expression retournait sur elle-même, alerte CodeQL).
  const pair = /^\s*[a-zA-Z]+:\s*(?:'[^'`$]*'|-?\d+(?:\.\d+)?)\s*$/
  const literal = text => [...text.matchAll(/style=\{\{([^}]*)\}\}/g)].some(m => m[1].split(',').every(p => pair.test(p)))
  expect(sources.filter(s => literal(s.text)).map(s => s.path)).toEqual([])
})
it('A27 : le nombre de styles en ligne ne remonte pas (plafond global et par fichier)', () => {
  const counts = sources.map(s => ({ path: s.path, n: (s.text.match(/style=\{\{/g) ?? []).length }))
  expect(counts.reduce((sum, c) => sum + c.n, 0)).toBeLessThanOrEqual(INLINE_TOTAL)
  expect(counts.filter(c => c.n > INLINE_PER_FILE).map(c => `${c.path} : ${c.n}`)).toEqual([])
})
