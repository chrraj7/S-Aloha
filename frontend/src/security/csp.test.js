import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { expect, it } from 'vitest'

// S5 (ADR-0018): the nginx CSP allows the inline theme script by its hash.
// Changing this script without updating the hash would block the theme in production.
it('the nginx CSP hash matches the inline script of index.html', () => {
  const html = readFileSync(resolve(process.cwd(), 'index.html'), 'utf8')
  // Real HTML parsing (jsdom's DOMParser), not a regular expression.
  const doc = new DOMParser().parseFromString(html, 'text/html')
  const scripts = [...doc.querySelectorAll('script:not([src])')].map(s => s.textContent)
  expect(scripts).toHaveLength(1)
  const hash = 'sha256-' + createHash('sha256').update(scripts[0]).digest('base64')
  const nginx = readFileSync(resolve(process.cwd(), 'nginx.conf'), 'utf8')
  expect(nginx).toContain(`'${hash}'`)
})
