import { expect, it } from 'vitest'
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'

// Findings 87, 91 and 93 of the 2026-11-30 audit: a status is shown by StatusBadge, a colour
// by the tokens and the classes, a date by the functions of `core/fields`. This test goes through the
// sources of the interface, tests excepted.
const ROOT = join(__dirname, '..')
const files = (dir) => readdirSync(dir).flatMap(name => {
  const path = join(dir, name)
  return statSync(path).isDirectory() ? files(path) : /\.jsx?$/.test(name) && !/\.test\.jsx?$/.test(name) ? [path] : []
})
const sources = files(ROOT).map(path => ({ path: relative(ROOT, path), text: readFileSync(path, 'utf8') }))
const offending = (re, allowed = []) => sources.filter(s => !allowed.includes(s.path) && re.test(s.text)).map(s => s.path)

it('finding 91: no inline style goes through the historical --navy alias', () => {
  expect(offending(/var\(--navy\)/)).toEqual([])
})

it('finding 93: a displayed date goes through core/fields, never through an inline toLocaleDateString', () => {
  // `exportCsv.js` writes the dates of the exported file, in the format Excel reads back.
  expect(offending(/toLocale(Date|Time)String\(/, ['core/fields.js'])).toEqual([])
})

it("ORG-12, ORG-14: neither UTC day nor workstation time outside core/fields (the organisation's time zone lives there)", () => {
  expect(offending(/new Date\(\)\.toISOString\(\)\.slice\(0, 10\)/)).toEqual([])
  expect(offending(/\.(getHours|getDate|getDay|getMonth|getFullYear|getMinutes)\(\)|\.setHours\(|toDateString\(/)).toEqual([])
})

it('finding 87: no status badge derived from its label', () => {
  expect(offending(/className=\{'badge ' \+ badge\(/)).toEqual([])
})

// Design audit of 2026-12-11, A27 (style debt): the historical aliases are removed from `:root`; an inline
// size goes through a token; the number of inline styles no longer goes up. Both ceilings go down with
// each clean-up pass, never the reverse: a new style goes through a class and the tokens.
it('A27: no historical colour alias (--muted, --danger, --line…), neither in the components nor in the style sheet', () => {
  const alias = /var\(--(ink|muted|line|blue|blue-soft|ok|warn|danger)\)/
  expect(offending(alias)).toEqual([])
  const css = readFileSync(join(ROOT, 'styles.css'), 'utf8')
  expect(alias.test(css)).toBe(false)
  expect(/^\s*--(ink|muted|line|blue|blue-soft|ok|warn|danger):/m.test(css)).toBe(false)
})

it('A27: in the stylesheets, a font size goes through a token of the scale, never through a number of pixels', () => {
  const sheets = dir => readdirSync(dir).flatMap(name => {
    const path = join(dir, name)
    return statSync(path).isDirectory() ? sheets(path) : name.endsWith('.css') ? [path] : []
  })
  // The walk does find the stylesheets: empty, the check would pass without reading anything.
  expect(sheets(ROOT).map(path => relative(ROOT, path))).toEqual(expect.arrayContaining(['styles.css', 'modules/service-configuration-management/map/map.css']))
  const css = sheets(ROOT).flatMap(path => readFileSync(path, 'utf8').split('\n')
    .filter(l => !l.trim().startsWith('--fs-')).map(l => ({ path: relative(ROOT, path), l })))
  expect(css.filter(({ l }) => /font-size:\s*[\d.]+px/.test(l)).map(({ path, l }) => `${path} : ${l.trim()}`)).toEqual([])
})

it('A27: an inline text size goes through a token, never through a number of pixels', () => {
  expect(offending(/fontSize: (\d|'\d+(\.\d+)?px')/)).toEqual([])
})

const INLINE_TOTAL = 15 // 12th pass of 2026-12-12: 15 measured (389 at the 1st), all computed
const INLINE_PER_FILE = 3 // the busiest file after the 12th pass
it('A27: an inline style only carries a computed value (width of a bar, indent by depth…)', () => {
  // Only literals (`style={{ marginTop: 16 }}`, `style={{ color: 'var(--x)' }}`): that is a class. Read pair by
  // pair, without nested quantifiers (a single expression backtracked on itself, CodeQL alert).
  const pair = /^\s*[a-zA-Z]+:\s*(?:'[^'`$]*'|-?\d+(?:\.\d+)?)\s*$/
  const literal = text => [...text.matchAll(/style=\{\{([^}]*)\}\}/g)].some(m => m[1].split(',').every(p => pair.test(p)))
  expect(sources.filter(s => literal(s.text)).map(s => s.path)).toEqual([])
})
it('A27: the number of inline styles does not go up (global and per-file ceiling)', () => {
  const counts = sources.map(s => ({ path: s.path, n: (s.text.match(/style=\{\{/g) ?? []).length }))
  expect(counts.reduce((sum, c) => sum + c.n, 0)).toBeLessThanOrEqual(INLINE_TOTAL)
  expect(counts.filter(c => c.n > INLINE_PER_FILE).map(c => `${c.path}: ${c.n}`)).toEqual([])
})
