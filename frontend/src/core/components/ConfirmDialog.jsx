import React, { useEffect, useRef, useId } from 'react'
import { createRoot } from 'react-dom/client'
import useFocusTrap, { closesBox } from '../useFocusTrap'

/**
 * Common confirmation dialog (finding 92 of the audit of 2026-11-30), instead of `window.confirm`: a title that names
 * the action, what it entails, two named buttons. The focus goes to "Cancel" first and does not leave the dialog,
 * Escape closes it; `danger` colours the action red. For a deletion that takes other elements with it: `DeleteDialog`.
 */
export function ConfirmDialog({ title, body, confirmLabel = 'Confirm', cancelLabel = 'Cancel', danger = false, onConfirm, onCancel }) {
  const uid = useId() // unique identifiers: the component may be rendered twice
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
 * Opens the dialog and returns a promise: true if the user confirms. The dialog mounts itself at the bottom of the
 * page and gives the focus back to the element that opened it.
 *   confirmAction({ title: 'Revoke the token “Editor”?', body: '…', confirmLabel: 'Revoke', danger: true })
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
