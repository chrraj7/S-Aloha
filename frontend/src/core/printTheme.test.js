import { afterEach, expect, it } from 'vitest'
import { printInLightTheme } from './printTheme'

let stop
afterEach(() => { stop?.(); document.documentElement.className = '' })

it('prints in the light theme and then gives back the chosen dark theme', () => {
  document.documentElement.classList.add('dark')
  stop = printInLightTheme()
  window.dispatchEvent(new Event('beforeprint'))
  expect(document.documentElement.classList.contains('dark')).toBe(false)
  window.dispatchEvent(new Event('afterprint'))
  expect(document.documentElement.classList.contains('dark')).toBe(true)
})

it('leaves the light theme as it is', () => {
  stop = printInLightTheme()
  window.dispatchEvent(new Event('beforeprint'))
  window.dispatchEvent(new Event('afterprint'))
  expect(document.documentElement.classList.contains('dark')).toBe(false)
})
