import React from 'react'
import { afterEach, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import CategoryInput from './CategoryInput'
import { withCategories } from '../useCategories'

afterEach(cleanup)

const categories = [{ name: 'Network', active: true }, { name: 'Ancienne', active: false }]

it('ADM-51: list of the active categories, the value outside the list stays displayed', () => {
  render(<CategoryInput categories={categories} value="Ancienne" onChange={() => {}} />)
  const select = screen.getByLabelText('Category')
  expect(select.tagName).toBe('SELECT')
  expect([...select.options].map(o => o.textContent)).toEqual(['—', 'Ancienne (not in the list)', 'Network'])
  expect(select.value).toBe('Ancienne')
})

it('ADM-51: without a list, free entry', () => {
  render(<CategoryInput categories={[]} value="Libre" onChange={() => {}} />)
  expect(screen.getByLabelText('Category').tagName).toBe('INPUT')
})

it('ADM-51: the form field becomes a list as soon as a category is active', () => {
  const config = { fields: [{ key: 'title' }, { key: 'category', label: 'Category', placeholder: 'x' }] }
  expect(withCategories(config, [])).toBe(config)
  const field = withCategories(config, categories).fields[1]
  expect(field.type).toBe('select')
  expect(field.options).toEqual(['Network'])
})
