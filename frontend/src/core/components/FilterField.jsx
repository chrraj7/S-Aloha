import React, { cloneElement, useId } from 'react'

/**
 * Filtre d'une barre `.registry-toolbar` : le champ sous un libellé toujours visible (un texte d'invite disparaît
 * dès que le filtre a une valeur). `width` borne le champ sur grand écran ; sur téléphone il prend la ligne.
 */
export default function FilterField({ label, width, children }) {
  const id = useId()
  return (
    <div className={'field' + (width ? ' sized' : '')} style={width ? { '--w': `${width}px` } : undefined}>
      <label htmlFor={id}>{label}</label>
      {cloneElement(children, { id })}
    </div>
  )
}
