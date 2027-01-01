import { describe, expect, it } from 'vitest'
import fs from 'node:fs'
import path from 'node:path'

describe('Découpage du bundle dans App.jsx (#995)', () => {
  it('charge Cartography et les pages secondaires via React.lazy et Suspense', () => {
    const src = fs.readFileSync(path.join(process.cwd(), 'src/App.jsx'), 'utf8')
    expect(src).toContain('Suspense')
    expect(src).toMatch(/const Cartography\s*=\s*lazy\(\(\)\s*=>\s*import\(/)
    expect(src).toMatch(/const Reporting\s*=\s*lazy\(\(\)\s*=>\s*import\(/)
    expect(src).toMatch(/const AccessTokensPage\s*=\s*lazy\(\(\)\s*=>\s*import\(/)
    expect(src).toMatch(/const NamingConventions\s*=\s*lazy\(\(\)\s*=>\s*import\(/)
    // Le socle reste chargé statiquement.
    expect(src).toMatch(/^import Layout from/m)
    expect(src).toMatch(/^import Login from/m)
    expect(src).toMatch(/^import Console from/m)
  })
})
