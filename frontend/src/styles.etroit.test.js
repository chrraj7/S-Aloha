import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { expect, it } from 'vitest'

// Revue du 2026-12-11 sur écran étroit (390 px) : la console défilait de côté de 212 px, le menu « Plus »
// d'une fiche sortait de l'écran, l'en-tête de l'import CSV poussait la page.
const css = readFileSync(resolve(process.cwd(), 'src/styles.css'), 'utf8')
const etroit = css.slice(css.lastIndexOf('@media (max-width: 640px) {', css.indexOf('table { position: relative; display: block; overflow-x: auto; }')))

it('un cadre qui défile en largeur encadre aussi ses éléments positionnés (`.sr-only` d’un en-tête de colonne)', () => {
  expect(css).toMatch(/^\.table-wrap \{ position: relative; overflow-x: auto; \}$/m)
  expect(css).toMatch(/^\.table-scroll \{ position: relative; overflow-x: auto; \}$/m)
  expect(css).toMatch(/^\.c-table \{ position: relative; overflow-x: auto;/m)
  expect(etroit).toMatch(/^ {2}table \{ position: relative; display: block; overflow-x: auto; \}$/m)
})

it('sur un écran étroit, le menu « Plus » s’ouvre sur la largeur de la barre d’actions', () => {
  expect(etroit).toMatch(/^ {2}\.record-actions \{ position: relative; \}$/m)
  expect(etroit).toMatch(/^ {2}\.more-menu \{ position: static; \}$/m)
  expect(etroit).toMatch(/^ {2}\.more-menu-list \{ left: 0; right: 0; min-width: 0; \}$/m)
})

it('ni un code en ligne long ni la grille « À suivre » ne poussent la page', () => {
  expect(etroit).toMatch(/^ {2}p code \{ overflow-wrap: anywhere; \}$/m)
  expect(css).toMatch(/^\.c-follow \{ display: grid; grid-template-columns: repeat\(auto-fit, minmax\(min\(380px, 100%\), 1fr\)\);/m)
})
