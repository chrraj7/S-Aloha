import React, { cloneElement, useId } from 'react'

/**
 * Filter of a `.registry-toolbar` bar: the field under an always visible label (placeholder text disappears as soon as
 * the filter has a value). `width` bounds the field on a large screen; on a phone it takes the whole line.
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
