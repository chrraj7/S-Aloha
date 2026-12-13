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

/** Verb of a step, when the practice gives none (`config.stepLabel(from, to)`). */
const VERBS = {
  'In progress': 'Take on', 'On hold': 'Put on hold', Resolved: 'Resolve',
  Closed: 'Close', Rejected: 'Reject', Cancelled: 'Cancel', Approved: 'Approve',
  Assessed: 'Assess', Authorised: 'Authorise', Scheduled: 'Schedule', 'Implemented': 'Implement', Fulfilled: 'Mark fulfilled',
}
export const stepLabel = (config, from, to) => config.stepLabel?.(from, to) ?? VERBS[to] ?? `Move to “${to}”`

/**
 * Main button of a record (maintainer's decision of 2026-12-12): the first step that moves forward. A step that the
 * practice declares `stops` or `goes back` (`config.stepIntent(from, to)`) stays outlined; without a forward step, no
 * filled button — "Withdraw", "Suspend", "Archive" or "Reopen" are no longer the most visible button.
 */
export const mainStep = (config, from, steps) => steps.find(s => !config.stepIntent?.(from, s))

/** Steps allowed from the current status (API graph), without the manager statuses for a User. */
export const nextSteps = (config, graph, record, isManager) => (graph?.[record.status] ?? [])
  .filter(s => s !== record.status && config.statuses.some(x => x.value === s && (!x.manager || isManager)))

/** Form values of a record, at the given status. */
const formAt = (config, record, status) => ({ ...toForm(config.fields, record), status })

/**
 * Fields of a step (F15, finding 38): those the target status makes mandatory, and those
 * it reveals (waiting reason, resolution, reopening reason…). Nothing else:
 * the rest of the record is edited block by block. `config.stepFields(status, record)`: the step's keys,
 * when the practice chooses them (sending date of a notification, without its content).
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
 * Saves changed fields onto the most recent record: a panel action that
 * reloaded the record in the meantime is not overwritten (finding 39). `config.keep(record)`: fields
 * outside the form sent back as they are.
 */
export const saveFields = (config, record, edited, status, opts, perimeterId = null) => config.api.update(record.id, {
  ...(config.keep?.(record) ?? {}), ...toPayload(config.fields, { ...formAt(config, record, status), ...edited }), status, perimeterId,
}, opts)

/** Shared dialog for steps, actions and forced transitions. */
function StepDialog({ title, intro, confirmLabel, config, record, initialStatus, fieldsFor, statusChoices, forced, isManager, onDone, onClose, step }) {
  const uid = useId() // unique identifiers: the component can be rendered twice
  // `config.stepDefaults(status, record)`: values offered by the step (sending date: now).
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
  // Required by the step but outside the dialog: to be completed first in the record.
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
        {/* `config.stepPreview(status, values, record)`: what the step freezes (content of a notification, DRG-07). */}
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

/** Change perimeter (PER-07): to a perimeter one also manages. */
function MoveDialog({ config, record, targets, onDone, onClose }) {
  const uid = useId() // unique identifiers: the component can be rendered twice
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
 * Action header of a record (F15, findings 38 and 48):
 * - the steps allowed from the current status, as buttons named after the step; each opens
 *   a dialog that asks only for the step's fields (resolution, reason…);
 * - `config.actions`: actions without a status change, with their fields
 *   ([{ label, fields: [keys], when(record, { isManager }) }], e.g. "Escalate…");
 * - "⋯ More": the Admin's forced transition (mandatory reason, SOC-05), perimeter
 *   change (PER-07), deletion (SOC-14).
 * `graph`: allowed transitions (useTransitions); `dialog`, `setDialog`: open dialog, held by the
 * record (a timeline can open a step); `onChanged(saved, message, error)` reloads the record and
 * shows the message.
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
  // The main button comes first; the others keep the order of the lifecycle.
  const ordered = main ? [main, ...next.filter(s => s !== main)] : next
  const forceable = isAdmin && graph
    ? config.statuses.map(s => s.value).filter(s => s !== record.status && !reachable(graph, record.status, s)) : []
  const canMove = isManager && targets.length > 1 && targets.some(p => p.id === record.perimeterId)
  const actions = readOnly ? [] : (config.actions ?? []).filter(a => !a.when || a.when(record, { isManager }))
  const open = d => { if (more.current) more.current.open = false; setDialog(d) }
  // The menu that holds "Delete…" does not stay open: Escape (focus returns to the button) or a click elsewhere closes it.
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
              <summary className="btn ghost small">⋯ More</summary>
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
