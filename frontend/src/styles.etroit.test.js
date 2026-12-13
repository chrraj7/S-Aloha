import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { expect, it } from 'vitest'

// Review of 2026-12-11 on a narrow screen (390 px): the console scrolled sideways by 212 px, the "More" menu
// of a record went off the screen, the header of the CSV import pushed the page.
const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
const etroit = css.slice(css.lastIndexOf('@media (max-width: 640px) {', css.indexOf('table { position: relative; display: block; overflow-x: auto; }')))

it('a frame that scrolls horizontally also frames its positioned elements (`.sr-only` of a column header)', () => {
  expect(css).toMatch(/^\.table-wrap \{ position: relative; overflow-x: auto; \}$/m)
  expect(css).toMatch(/^\.table-scroll \{ position: relative; overflow-x: auto; \}$/m)
  expect(css).toMatch(/^\.c-table \{ position: relative; overflow-x: auto;/m)
  expect(etroit).toMatch(/^ {2}table \{ position: relative; display: block; overflow-x: auto; \}$/m)
})

it('on a narrow screen, the "More" menu opens across the width of the action bar', () => {
  expect(etroit).toMatch(/^ {2}\.record-actions \{ position: relative; \}$/m)
  expect(etroit).toMatch(/^ {2}\.more-menu \{ position: static; \}$/m)
  expect(etroit).toMatch(/^ {2}\.more-menu-list \{ left: 0; right: 0; min-width: 0; \}$/m)
})

it('neither a long inline code nor the "To follow up" grid push the page', () => {
  expect(etroit).toMatch(/^ {2}p code \{ overflow-wrap: anywhere; \}$/m)
  expect(css).toMatch(/^\.c-follow \{ display: grid; grid-template-columns: repeat\(auto-fit, minmax\(min\(380px, 100%\), 1fr\)\);/m)
})
