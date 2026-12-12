import React from 'react'
import { activeNames } from '../useCategories'

/**
 * ADM-51 : catégorie choisie dans la liste de la pratique dès qu'elle en a une ; une valeur
 * déjà portée hors liste reste affichée. Sans liste (ou pendant le chargement), saisie libre.
 */
export default function CategoryInput({ categories, value, onChange, disabled, placeholder, id }) {
  const names = activeNames(categories)
  if (names.length === 0)
    return <input id={id} value={value ?? ''} onChange={onChange} disabled={disabled} placeholder={placeholder} aria-label={id ? undefined : 'Category'} />
  return (
    <select id={id} value={value ?? ''} onChange={onChange} disabled={disabled} aria-label={id ? undefined : 'Category'}>
      <option value="">—</option>
      {value && !names.includes(value) && <option value={value}>{value} (not in the list)</option>}
      {names.map(n => <option key={n}>{n}</option>)}
    </select>
  )
}
