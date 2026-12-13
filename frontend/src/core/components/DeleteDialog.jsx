import React, { useEffect, useRef, useState } from 'react'
import useFocusTrap, { closesBox } from '../useFocusTrap'

/**
 * SOC-14 (M8): confirmation of a permanent deletion. Recalls what is deleted (`reference`, `title`) and what goes with
 * it (`impacts`: [{ label, count }]); the focus goes to "Cancel" first, Escape closes. `onConfirm` returns a promise:
 * its error is shown in the dialog, which stays open. For another permanent operation (merge of duplicates, ADM-43):
 * `heading`, `impactsLabel`, `confirmLabel` and `footnote` replace the texts of the deletion.
 */
export default function DeleteDialog({ title, reference, impacts = [], note, onConfirm, onClose,
  heading, impactsLabel = 'Also deleted with it:', confirmLabel = 'Delete permanently',
  footnote = 'The deletion is permanent; it remains traced in the audit log.' }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const cancel = useRef(null)
  const box = useRef(null)
  useFocusTrap(box)
  useEffect(() => {
    cancel.current?.focus()
    const onKey = e => { if (closesBox(e, box)) onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  const confirm = () => {
    setBusy(true)
    Promise.resolve(onConfirm()).catch(e => { setError(e.message); setBusy(false) })
  }
  return (
    <div className="modal-backdrop" onClick={e => e.target === e.currentTarget && !busy && onClose()}>
      <div ref={box} className="modal" role="alertdialog" aria-modal="true" aria-labelledby="delete-title" aria-describedby="delete-body">
        <h2 id="delete-title">{heading ?? <>Delete {reference ? <b>{reference}</b> : 'this item'} ?</>}</h2>
        <div id="delete-body">
          {title && <p className="modal-subject">{title}</p>}
          {impacts.length > 0 ? (
            <>
              <p>{impactsLabel}</p>
              <ul className="plain-list modal-impacts">
                {impacts.map(i => <li key={i.label}><b>{i.count}</b> {i.label}</li>)}
              </ul>
            </>
          ) : <p>Nothing else is attached to this item.</p>}
          {note && <p className="muted small">{note}</p>}
          <p className="muted small">{footnote}</p>
        </div>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="actions modal-actions">
          <button ref={cancel} className="btn ghost" onClick={onClose} disabled={busy}>Cancel</button>
          <button className="btn danger" onClick={confirm} disabled={busy}>{busy ? 'In progress…' : confirmLabel}</button>
        </div>
      </div>
    </div>
  )
}
