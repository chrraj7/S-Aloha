import React, { useEffect, useRef, useState, useId } from 'react'
import { useNavigate } from 'react-router-dom'
import { getUser } from '../../api'
import { reachable } from '../useTransitions'
import useManagerOn from '../useManagerOn'
import usePerimeters from '../usePerimeters'
import RecordForm, { applies, isRequired, toForm, toPayload } from './RecordForm'
import PerimeterSelect from './PerimeterSelect'
import DeleteDialog from './DeleteDialog'
import useFocusTrap, { closesBox } from '../useFocusTrap'

/** Verbe d'une étape, quand la pratique n'en donne pas (`config.stepLabel(de, vers)`). */
const VERBS = {
  'In progress': 'Take on', 'On hold': 'Put on hold', Resolved: 'Resolve', Résolue: 'Resolve',
  Closed: 'Close', Closed: 'Close', Rejected: 'Reject', Rejected: 'Reject', Cancelled: 'Cancel', Approved: 'Approve',
  Assessed: 'Assess', Authorised: 'Authorise', Scheduled: 'Schedule', 'Implemented': 'Implement', Fulfilled: 'Mark fulfilled',
}
export const stepLabel = (config, from, to) => config.stepLabel?.(from, to) ?? VERBS[to] ?? `Move to “${to}”`

/**
 * Bouton principal d'une fiche (décision du mainteneur du 2026-12-12) : le premier pas qui avance. Une étape que la
 * pratique déclare `arrête` ou `recule` (`config.stepIntent(de, vers)`) reste en contour ; sans pas qui avance, aucun
 * bouton plein — « Retirer », « Suspendre », « Archiver » ou « Rouvrir » ne sont plus le bouton le plus visible.
 */
export const mainStep = (config, from, steps) => steps.find(s => !config.stepIntent?.(from, s))

/** Étapes permises depuis le statut courant (graphe de l'API), sans les statuts de gestionnaire pour un User. */
export const nextSteps = (config, graph, record, isManager) => (graph?.[record.status] ?? [])
  .filter(s => s !== record.status && config.statuses.some(x => x.value === s && (!x.manager || isManager)))

/** Valeurs de formulaire d'un enregistrement, au statut donné. */
const formAt = (config, record, status) => ({ ...toForm(config.fields, record), status })

/**
 * Champs d'une étape (F15, constat 38) : ceux que le statut d'arrivée rend obligatoires, et ceux
 * qu'il fait apparaître (motif d'attente, résolution, motif de réouverture…). Rien d'autre :
 * le reste de la fiche se modifie par bloc. `config.stepFields(statut, record)` : les clés de l'étape,
 * quand la pratique les choisit (date d'envoi d'une déclaration, sans son contenu).
 */
export const stepFields = (config, record, target) => {
  const own = config.stepFields?.(target, record)
  if (own) return config.fields.filter(fd => own.includes(fd.key) && (!fd.show || fd.show(record)))
  const before = formAt(config, record, record.status)
  const after = formAt(config, record, target)
  return config.fields.filter(fd => fd.type !== 'heading' && !fd.onlyCreate && (!fd.show || fd.show(record))
    && applies(fd, after, record) && (fd.requiredIn?.includes(target) || !applies(fd, before, record)))
}

/**
 * Enregistre des champs modifiés sur l'enregistrement le plus récent : une action d'encadré qui
 * a rechargé la fiche entre-temps n'est pas effacée (constat 39). `config.keep(record)` : champs
 * hors formulaire renvoyés tels quels.
 */
export const saveFields = (config, record, edited, status, opts, perimeterId = null) => config.api.update(record.id, {
  ...(config.keep?.(record) ?? {}), ...toPayload(config.fields, { ...formAt(config, record, status), ...edited }), status, perimeterId,
}, opts)

/** Boîte commune des étapes, actions et transitions forcées. */
function StepDialog({ title, intro, confirmLabel, config, record, initialStatus, fieldsFor, statusChoices, forced, isManager, onDone, onClose, step }) {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  // `config.stepDefaults(statut, record)` : valeurs proposées par l'étape (date d'envoi : maintenant).
  const defaults = (step && config.stepDefaults?.(initialStatus, record)) ?? {}
  const [f, setF] = useState(() => ({ ...formAt(config, record, initialStatus), ...defaults }))
  const [edited, setEdited] = useState(() => ({ status: initialStatus, ...defaults }))
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const box = useRef(null)
  useFocusTrap(box)
  useEffect(() => {
    box.current?.querySelector('input, select, textarea, button')?.focus()
    const onKey = e => { if (!busy && closesBox(e, box)) onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])   // eslint-disable-line react-hooks/exhaustive-deps
  const change = patch => { setEdited(prev => ({ ...prev, ...patch })); setF(prev => ({ ...prev, ...patch })) }
  const fields = fieldsFor(f.status)
  const empty = fd => f[fd.key] === '' || f[fd.key] === null || f[fd.key] === undefined
  const missing = fields.filter(fd => isRequired(fd, f) && applies(fd, f, record) && empty(fd)).map(fd => fd.label)
  // Exigés par l'étape mais hors de la boîte : à compléter d'abord dans la fiche.
  const elsewhere = config.fields.filter(fd => fd.requiredIn?.includes(f.status) && !fields.includes(fd)
    && (!fd.show || fd.show(record)) && applies(fd, f, record) && empty(fd)).map(fd => fd.label)
  const blocked = missing.length > 0 || elsewhere.length > 0 || (forced && (!reason.trim() || f.status === record.status))
  const submit = () => {
    setBusy(true)
    const { status, ...values } = edited
    saveFields(config, record, values, status ?? f.status, forced ? { force: true, reason: reason.trim() } : undefined)
      .then(saved => onDone(saved, f.status))
      .catch(e => { setError(e.message); setBusy(false) })
  }
  return (
    <div className="modal-backdrop" onClick={e => e.target === e.currentTarget && !busy && onClose()}>
      <div className="modal neutral" role="dialog" aria-modal="true" aria-labelledby={uid + '-title'} ref={box}>
        <h2 id={uid + '-title'}>{title}</h2>
        {intro && <p className="muted small">{intro}</p>}
        {statusChoices && (
          <div className="field"><label htmlFor={uid + '-status'}>Target status</label>
            <select id={uid + '-status'} value={f.status} onChange={e => change({ status: e.target.value })}>
              <option value={record.status} disabled>—</option>
              {statusChoices.map(s => <option key={s}>{s}</option>)}
            </select></div>)}
        {fields.length > 0 && <RecordForm fields={fields} form={f} onChange={change} isManager={isManager} record={record} />}
        {/* `config.stepPreview(statut, valeurs, record)` : ce que l'étape fige (contenu d'une déclaration, DRG-07). */}
        {step && config.stepPreview?.(f.status, f, record)}
        {forced && (
          <div className="field"><label htmlFor={uid + '-reason'}>Reason for the forced transition *</label>
            <input id={uid + '-reason'} value={reason} onChange={e => setReason(e.target.value)} aria-required="true"
              placeholder="Traced in the audit log" /></div>)}
        {missing.length > 0 && <p className="muted small" role="status">To fill in: {missing.join(', ')}.</p>}
        {elsewhere.length > 0 && <p className="notice warn small" role="status">To complete first in the record: {elsewhere.join(', ')}.</p>}
        {error && <div className="error" role="alert">{error}</div>}
        <div className="actions modal-actions">
          <button type="button" className="btn ghost" onClick={onClose} disabled={busy}>Cancel</button>
          <button type="button" className={forced ? 'btn danger' : 'btn'} onClick={submit} disabled={busy || blocked}>
            {busy ? 'In progress…' : confirmLabel}</button>
        </div>
      </div>
    </div>
  )
}

/** Changer de périmètre (PER-07) : vers un périmètre dont on est aussi gestionnaire. */
function MoveDialog({ config, record, targets, onDone, onClose }) {
  const uid = useId() // identifiants uniques : le composant peut être rendu deux fois
  const [perimeterId, setPerimeterId] = useState(record.perimeterId)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const box = useRef(null)
  useFocusTrap(box)
  const submit = () => {
    setBusy(true)
    saveFields(config, record, {}, record.status, undefined, perimeterId).then(onDone).catch(e => { setError(e.message); setBusy(false) })
  }
  return (
    <div className="modal-backdrop" onClick={e => e.target === e.currentTarget && !busy && onClose()}>
      <div ref={box} className="modal neutral" role="dialog" aria-modal="true" aria-labelledby={uid + '-title'}>
        <h2 id={uid + '-title'}>Change {record.reference} to another perimeter</h2>
        <PerimeterSelect perimeters={targets} value={perimeterId} onChange={setPerimeterId} />
        {error && <div className="error" role="alert">{error}</div>}
        <div className="actions modal-actions">
          <button type="button" className="btn ghost" onClick={onClose} disabled={busy}>Cancel</button>
          <button type="button" className="btn" onClick={submit} disabled={busy || perimeterId === record.perimeterId}>Move</button>
        </div>
      </div>
    </div>
  )
}

/**
 * En-tête d'action d'une fiche (F15, constats 38 et 48) :
 * - les étapes permises depuis le statut courant, en boutons nommés par l'étape ; chacun ouvre
 *   une boîte qui ne demande que les champs de l'étape (résolution, motif…) ;
 * - `config.actions` : actions sans changement de statut, avec leurs champs
 *   ([{ label, fields: [clés], when(record, { isManager }) }], ex. « Escalader… ») ;
 * - « ⋯ Plus » : transition forcée de l'Admin (motif obligatoire, SOC-05), changement de
 *   périmètre (PER-07), suppression (SOC-14).
 * `graph` : transitions permises (useTransitions) ; `dialog`, `setDialog` : boîte ouverte, tenue par la
 * fiche (une frise peut ouvrir une étape) ; `onChanged(saved, message, error)` recharge la fiche et
 * affiche le message.
 */
export default function RecordActions({ config, record, graph, onChanged, dialog, setDialog }) {
  const isAdmin = getUser()?.role === 'Admin'
  const isManager = useManagerOn(record.perimeterId)
  const targets = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const nav = useNavigate()
  const more = useRef(null)
  const readOnly = config.managerOnly && !isManager
  const next = nextSteps(config, graph, record, isManager)
  const main = mainStep(config, record.status, next)
  // Le bouton principal vient en premier ; les autres gardent l'ordre du cycle.
  const ordered = main ? [main, ...next.filter(s => s !== main)] : next
  const forceable = isAdmin && graph
    ? config.statuses.map(s => s.value).filter(s => s !== record.status && !reachable(graph, record.status, s)) : []
  const canMove = isManager && targets.length > 1 && targets.some(p => p.id === record.perimeterId)
  const actions = readOnly ? [] : (config.actions ?? []).filter(a => !a.when || a.when(record, { isManager }))
  const open = d => { if (more.current) more.current.open = false; setDialog(d) }
  // Le menu qui porte « Supprimer… » ne reste pas ouvert : Échap (le focus revient au bouton) ou un clic ailleurs le ferment.
  useEffect(() => {
    const shut = e => {
      const menu = more.current
      if (!menu?.open) return
      if (e.type === 'keydown') { if (e.key === 'Escape') { menu.open = false; menu.querySelector('summary')?.focus() } }
      else if (!menu.contains(e.target)) menu.open = false
    }
    document.addEventListener('keydown', shut)
    document.addEventListener('mousedown', shut)
    return () => { document.removeEventListener('keydown', shut); document.removeEventListener('mousedown', shut) }
  }, [])
  const close = () => setDialog(null)
  const done = (saved, target) => {
    close()
    onChanged(saved, target && saved.status !== target
      ? `Saved. Status moved back to “${saved.status}”: a manager must validate it again.`
      : target && target !== record.status ? `Status: ${saved.status}.` : 'Changes saved.')
  }
  const askRemove = () => config.api.deletion(record.id).then(p => open({ kind: 'delete', preview: p }))
    .catch(e => onChanged(null, e.message, true))

  return (
    <>
      {(next.length > 0 || actions.length > 0 || forceable.length > 0 || canMove || isAdmin) && (
        <div className="record-actions" role="group" aria-label="Record actions">
          {!readOnly && ordered.map(s => (
            <button key={s} type="button" className={'btn small' + (s === main ? '' : ' ghost')}
              onClick={() => open({ kind: 'step', target: s })}>{stepLabel(config, record.status, s)}…</button>))}
          {actions.map(a => (
            <button key={a.label} type="button" className="btn ghost small" onClick={() => open({ kind: 'action', action: a })}>{a.label}</button>))}
          {(forceable.length > 0 || canMove || isAdmin) && (
            <details className="more-menu" ref={more}>
              <summary className="btn ghost small">⋯ Plus</summary>
              <div className="more-menu-list" role="group" aria-label="Other actions">
                {forceable.length > 0 && <button type="button" className="more-menu-item" onClick={() => open({ kind: 'force' })}>Force a transition…</button>}
                {canMove && <button type="button" className="more-menu-item" onClick={() => open({ kind: 'move' })}>Change perimeter…</button>}
                {isAdmin && <button type="button" className="more-menu-item danger" onClick={askRemove}>Delete…</button>}
              </div>
            </details>)}
        </div>)}
      {dialog?.kind === 'step' && (
        <StepDialog config={config} record={record} isManager={isManager} initialStatus={dialog.target} step
          title={`${stepLabel(config, record.status, dialog.target)}: ${record.reference}`}
          intro={`${record.status} → ${dialog.target}`} confirmLabel={stepLabel(config, record.status, dialog.target)}
          fieldsFor={s => stepFields(config, record, s)} onDone={done} onClose={close} />)}
      {dialog?.kind === 'action' && (
        <StepDialog config={config} record={record} isManager={isManager} initialStatus={record.status}
          title={`${dialog.action.label.replace(/…$/, '')}: ${record.reference}`} intro={dialog.action.intro}
          confirmLabel={dialog.action.label.replace(/…$/, '')}
          fieldsFor={() => config.fields.filter(fd => dialog.action.fields.includes(fd.key))} onDone={done} onClose={close} />)}
      {dialog?.kind === 'force' && (
        <StepDialog config={config} record={record} isManager={isManager} initialStatus={record.status} forced
          title={`Force a transition: ${record.reference}`} statusChoices={forceable}
          intro="Outside the practice's lifecycle: reserved for the Admin, with a reason traced in the audit log."
          confirmLabel="Force the transition" fieldsFor={s => (s === record.status ? [] : stepFields(config, record, s))}
          onDone={done} onClose={close} />)}
      {dialog?.kind === 'move' && <MoveDialog config={config} record={record} targets={targets} onDone={saved => done(saved)} onClose={close} />}
      {dialog?.kind === 'delete' && (
        <DeleteDialog reference={dialog.preview.reference} title={dialog.preview.title} impacts={dialog.preview.impacts}
          onConfirm={() => config.api.remove(record.id).then(() => nav(config.basePath))} onClose={close} />)}
    </>
  )
}
