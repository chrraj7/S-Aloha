import { expect, it } from 'vitest'
import { improvementConfig } from './config'

it('SCM-07 : une amélioration proposée depuis un constat d’exercice porte la source « Exercice »', () => {
  const source = improvementConfig.fields.find(f => f.key === 'source')
  expect(source.options).toContain('Exercice')
  // La source proposée par défaut reste la suggestion.
  expect(source.default).toBe('Suggestion')
})
