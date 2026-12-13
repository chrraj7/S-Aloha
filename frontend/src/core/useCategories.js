import { useEffect, useMemo, useState } from 'react'
import { api } from '../api'

/** ADM-50: categories of a practice (incident, problem), loaded once; null while loading. */
export default function useCategories(practice) {
  const [categories, setCategories] = useState(null)
  useEffect(() => {
    Promise.resolve().then(() => api.categories.list(practice)).then(setCategories).catch(() => setCategories([]))
  }, [practice])
  return categories
}

/** Names of the active categories: the only ones that can be chosen (ADM-51). */
export const activeNames = categories => (categories ?? []).filter(c => c.active).map(c => c.name)

/**
 * ADM-51: as soon as the practice has a list, the category is chosen from the list; a value
 * already carried outside the list (disabled, earlier) stays displayed. Without a list, free entry.
 */
export function withCategories(config, categories) {
  const names = activeNames(categories)
  if (names.length === 0) return config
  return {
    ...config,
    fields: config.fields.map(f => (f.key === 'category'
      ? { key: f.key, label: f.label, type: 'select', options: names, keepUnknown: v => `${v} (not in the list)` }
      : f))
  }
}

/** Hook: the configuration completed with the categories (null while either one is loading). */
export function useCategoryConfig(config, practice) {
  const categories = useCategories(practice)
  return useMemo(() => (config && categories ? withCategories(config, categories) : null), [config, categories])
}
