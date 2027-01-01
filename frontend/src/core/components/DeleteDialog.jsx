import React, { useEffect, useId, useRef, useState } from 'react'
import useFocusTrap, { closesBox } from '../useFocusTrap'

/**
 * SOC-14 (M8) : confirmation d'une suppression définitive. Rappelle ce qui est supprimé
 * (`reference`, `title`) et ce qui part avec (`impacts` : [{ label, count }]) ; le focus
 * va d'abord sur « Annuler », Échap ferme. `onConfirm` renvoie une promesse : son erreur
 * s'affiche dans la boîte, qui reste ouverte. Pour une autre opération définitive (fusion des
 * doublons, ADM-43) : `heading`, `impactsLabel`, `confirmLabel` et `footnote` remplacent les textes
 * de la suppression.
 */
export default function DeleteDialog({ title, reference, impacts = [], note, onConfirm, onClose,
  heading, impactsLabel = 'Partent aussi avec la suppression :', confirmLabel = 'Supprimer définitivement',
  footnote = 'La suppression est définitive ; elle reste tracée au journal d\'audit.' }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const uid = useId() // identifiants uniques : deux boîtes peuvent être rendues ensemble
  // L'écouteur d'Échap est posé une fois : il lit l'état de la suppression par une référence. Pendant qu'elle court,
  // Échap ne ferme pas plus que le clic sur le fond (#1017).
  const busyNow = useRef(false)
  busyNow.current = busy
  const cancel = useRef(null)
  const box = useRef(null)
  useFocusTrap(box)
  useEffect(() => {
    cancel.current?.focus()
    const onKey = e => { if (closesBox(e, box) && !busyNow.current) onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  const confirm = () => {
    setBusy(true)
    Promise.resolve(onConfirm()).catch(e => { setError(e.message); setBusy(false) })
  }
  return (
    <div className="modal-backdrop" onClick={e => e.target === e.currentTarget && !busy && onClose()}>
      <div ref={box} className="modal" role="alertdialog" aria-modal="true" aria-labelledby={uid + '-title'} aria-describedby={uid + '-body'}>
        <h2 id={uid + '-title'}>{heading ?? <>Supprimer {reference ? <b>{reference}</b> : 'cet élément'} ?</>}</h2>
        <div id={uid + '-body'}>
          {title && <p className="modal-subject">{title}</p>}
          {impacts.length > 0 ? (
            <>
              <p>{impactsLabel}</p>
              <ul className="plain-list modal-impacts">
                {impacts.map(i => <li key={i.label}><b>{i.count}</b> {i.label}</li>)}
              </ul>
            </>
          ) : <p>Rien d'autre n'est rattaché à cet élément.</p>}
          {note && <p className="muted small">{note}</p>}
          <p className="muted small">{footnote}</p>
        </div>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="actions modal-actions">
          <button ref={cancel} className="btn ghost" onClick={onClose} disabled={busy}>Annuler</button>
          <button className="btn danger" onClick={confirm} disabled={busy}>{busy ? 'En cours…' : confirmLabel}</button>
        </div>
      </div>
    </div>
  )
}
