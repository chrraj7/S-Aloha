import React, { useEffect, useRef, useId } from 'react'
import { createRoot } from 'react-dom/client'
import useFocusTrap, { closesBox } from '../useFocusTrap'

/**
 * Boîte de confirmation commune (constat 92 de l'audit du 2026-11-30), à la place de
 * `window.confirm` : un titre qui nomme l'action, ce qu'elle entraîne, deux boutons nommés.
 * Le focus va d'abord sur « Annuler » et ne sort pas de la boîte, Échap ferme ; `danger` colore l'action en rouge.
 * Pour une suppression qui emporte d'autres éléments : `DeleteDialog`.
 */
export function ConfirmDialog({ title, body, confirmLabel = 'Confirmer', cancelLabel = 'Annuler', danger = false, onConfirm, onCancel }) {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  const cancel = useRef(null)
  const box = useRef(null)
  useFocusTrap(box)
  useEffect(() => {
    cancel.current?.focus()
    const onKey = e => { if (closesBox(e, box)) onCancel() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])   // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <div className="modal-backdrop" onClick={e => e.target === e.currentTarget && onCancel()}>
      <div ref={box} className={danger ? 'modal' : 'modal neutral'} role="alertdialog" aria-modal="true" aria-labelledby={uid + '-title'} aria-describedby={body ? uid + '-body' : undefined}>
        <h2 id={uid + '-title'}>{title}</h2>
        {body && <p id={uid + '-body'}>{body}</p>}
        <div className="actions modal-actions">
          <button ref={cancel} type="button" className="btn ghost" onClick={onCancel}>{cancelLabel}</button>
          <button type="button" className={danger ? 'btn danger' : 'btn'} onClick={onConfirm}>{confirmLabel}</button>
        </div>
      </div>
    </div>
  )
}

/**
 * Ouvre la boîte et rend une promesse : vrai si l'utilisateur confirme. La boîte se monte
 * d'elle-même au bas de la page et rend le focus à l'élément qui l'a ouverte.
 *   confirmAction({ title: 'Révoquer le jeton « Éditeur » ?', body: '…', confirmLabel: 'Révoquer', danger: true })
 *     .then(ok => ok && api.tokens.revoke(id))
 */
export function confirmAction(options) {
  const opener = document.activeElement
  const host = document.createElement('div')
  document.body.appendChild(host)
  const root = createRoot(host)
  return new Promise(resolve => {
    const close = ok => {
      resolve(ok)
      queueMicrotask(() => { root.unmount(); host.remove(); opener?.focus?.() })
    }
    root.render(<ConfirmDialog {...options} onConfirm={() => close(true)} onCancel={() => close(false)} />)
  })
}
