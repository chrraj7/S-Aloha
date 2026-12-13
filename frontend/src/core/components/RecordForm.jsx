import React, { useId } from 'react'
import DirectoryPicker from './DirectoryPicker'
import { getUser } from '../../api'
import { AssigneeIcon } from './icons'
import { fromZonedInput, toZonedInput, zoneLabel } from '../fields'

/*
 * Form described by a list of fields (module configuration):
 *   { key, label, type, options, required, default, full, create, readOnly, managerOnly, placeholder, rows }
 * type: text (default), textarea, select, date, datetime, number, checkbox,
 *       person (AD user/group: keys `key` and `nameKey`, `typeKey` optional).
 * `create: false` hides the field in the creation form, `onlyCreate` outside
 * creation (proposal data, such as the originating record); `boolean`: list
 * Yes / No / not filled in, sent as true, false or null; `numeric`
 * sends the value of a list as a number (identifier, step…); `managerOnly`
 * freezes the field for anyone who is neither Manager nor Admin (major incident, INC-13); as a function
 * of the values typed in, only when it holds (score of a validated improvement, CSI-12).
 * `when(form, record)` shows the field only if the condition holds (portfolio fields for
 * an application, CFG-43; fields of a step, according to the chosen status and that of the
 * record, F15 finding 47); `requiredIn`: statuses that make the field mandatory; `hint`: help below the field; `type: 'heading'`: subheading of a
 * block of fields (without a value), subject to the same `when`. `hint` can depend on the values (function).
 */

const capitalized = s => s.charAt(0).toUpperCase() + s.slice(1)

/** Fields that carry a value (subheadings have none). */
const valued = fields => fields.filter(fd => fd.type !== 'heading')

/** Does the field apply to the values typed in (and to the record, on a record page)? */
export const applies = (fd, form, record) => !fd.when || fd.when(form, record)

/** Is the field mandatory, always or for the chosen status (`requiredIn`)? */
export const isRequired = (fd, form) => !!fd.required || !!fd.requiredIn?.includes(form.status)

/** Field reserved for managers: always, or according to the values typed in. */
const managerOnly = (fd, form) => (typeof fd.managerOnly === 'function' ? fd.managerOnly(form) : !!fd.managerOnly)

/** Help of the field: text, or function of the values typed in. */
const hintOf = (fd, form) => (typeof fd.hint === 'function' ? fd.hint(form) : fd.hint)

/** Form values from an API record (or from default values). */
export function toForm(fields, record = {}) {
  const f = {}
  for (const fd of valued(fields)) {
    const v = record[fd.key] ?? fd.default
    if (fd.type === 'date') f[fd.key] = v ? String(v).slice(0, 10) : ''
    // ORG-14: a "date and time" field is read and entered in the organisation's time, whatever the workstation.
    else if (fd.type === 'datetime') f[fd.key] = v ? toZonedInput(v) : ''
    else if (fd.type === 'checkbox') f[fd.key] = !!v
    else if (fd.boolean) f[fd.key] = v === true ? 'true' : v === false ? 'false' : ''
    else f[fd.key] = v ?? ''
    if (fd.type === 'person') {
      f[fd.nameKey] = record[fd.nameKey] ?? ''
      if (fd.typeKey) f[fd.typeKey] = record[fd.typeKey] ?? ''
    }
  }
  return f
}

/** Request body from the form values. */
export function toPayload(fields, form) {
  const p = {}
  for (const fd of valued(fields)) {
    const v = form[fd.key]
    // ORG-11: a calendar date is sent at midnight UTC of its date ("2026-12-07" → 2026-12-07T00:00:00Z).
    if (fd.type === 'date') p[fd.key] = v ? new Date(v).toISOString() : null
    else if (fd.type === 'datetime') p[fd.key] = v ? fromZonedInput(v) : null
    else if (fd.type === 'number') p[fd.key] = v === '' || v === null ? null : Number(v)
    else if (fd.type === 'select') p[fd.key] = v === '' ? null : fd.numeric ? Number(v) : fd.boolean ? v === 'true' : v
    else p[fd.key] = v
    if (fd.type === 'person') {
      p[fd.nameKey] = form[fd.nameKey] || null
      if (fd.typeKey) p[fd.typeKey] = form[fd.typeKey] || null
      p[fd.key] = v || null
    }
  }
  return p
}

function PersonInput({ fd, form, onChange, disabled, id: inputId }) {
  const id = form[fd.key]
  const set = (entry) => onChange({
    [fd.key]: entry?.id ?? '', [fd.nameKey]: entry?.displayName ?? '',
    ...(fd.typeKey ? { [fd.typeKey]: entry?.type ?? '' } : {})
  })
  return (
    <>
      {id && (
        <span className="chip">
          <AssigneeIcon type={form[fd.typeKey]} /> {form[fd.nameKey] || id}
          {!disabled && <button type="button" onClick={() => set(null)} title="Remove" aria-label={`Remove ${form[fd.nameKey] || id}`}>×</button>}
        </span>
      )}
      {!disabled && <DirectoryPicker id={inputId} onPick={set} placeholder={id ? 'Replace…' : 'Search the directory…'} />}
    </>
  )
}

function Field({ fd, form, onChange, disabled, record }) {
  // Finding 46 (2026-11-30 audit): the label designates its control, the requirement and the help are tied to it.
  const id = useId()
  const hint = hintOf(fd, form)
  const required = isRequired(fd, form)
  // ORG-14: the time zone of the entry is stated next to a "date and time" field.
  const zoned = fd.type === 'datetime'
  const describedBy = [hint && id + '-aide', zoned && id + '-fuseau'].filter(Boolean).join(' ') || undefined
  const a11y = { id, 'aria-required': required || undefined, 'aria-describedby': describedBy }
  const v = form[fd.key]
  // `options(form, record)`: choices that depend on the record (closure codes of a problem according to its status).
  const options = typeof fd.options === 'function' ? fd.options(form, record) : fd.options
  const set = e => onChange({ [fd.key]: fd.type === 'checkbox' ? e.target.checked : e.target.value })
  let input
  switch (fd.type) {
    case 'textarea':
      input = <textarea {...a11y} rows={fd.rows ?? 4} value={v} onChange={set} disabled={disabled} placeholder={fd.placeholder} />
      break
    case 'select':
      input = (
        <select {...a11y} value={v} onChange={set} disabled={disabled}>
          {!fd.required && <option value="">—</option>}
          {fd.keepUnknown && v !== '' && !options.some(o => (typeof o === 'object' ? o.value : o) === v)
            && <option value={v}>{fd.keepUnknown(v)}</option>}
          {options.map(o => typeof o === 'object'
            ? <option key={o.value} value={o.value}>{o.label}</option>
            : <option key={o}>{o}</option>)}
        </select>)
      break
    case 'date': input = <input {...a11y} type="date" value={v} onChange={set} disabled={disabled} />; break
    case 'time': input = <input {...a11y} type="time" value={v} onChange={set} disabled={disabled} />; break
    case 'datetime': input = <input {...a11y} type="datetime-local" value={v} onChange={set} disabled={disabled} />; break
    case 'number': input = <input {...a11y} type="number" step="any" value={v} onChange={set} disabled={disabled} />; break
    case 'checkbox':
      input = (
        <label className="check-field">
          <input {...a11y} type="checkbox" checked={v} onChange={set} disabled={disabled} /> {fd.checkboxLabel}
        </label>)
      break
    case 'person': input = <PersonInput fd={fd} form={form} onChange={onChange} disabled={disabled} id={id} />; break
    default: input = <input {...a11y} value={v} onChange={set} disabled={disabled} placeholder={fd.placeholder} />
  }
  return (
    <div className={'field' + (fd.full || fd.type === 'textarea' ? ' full' : '')} data-field={fd.key}>
      <label htmlFor={id}>{fd.label}{required && ' *'}</label>
      {input}
      {zoned && <small className="field-hint" id={id + '-fuseau'}>{capitalized(zoneLabel())}</small>}
      {hint && <small className="field-hint" id={id + '-aide'}>{hint}</small>}
    </div>
  )
}

/**
 * Grid of fields; `onChange` receives a partial object to merge into `form`.
 * `isManager`: manager role on the record's perimeter (PER-06), computed
 * by the record page; without it, the AD role.
 */
export default function RecordForm({ fields, form, onChange, disabled, creating, isManager: managerHere, record }) {
  const isManager = managerHere ?? ['Admin', 'Manager'].includes(getUser()?.role)
  return (
    <div className="form-grid">
      {fields.filter(fd => !(creating && fd.create === false) && !(!creating && fd.onlyCreate) && applies(fd, form, record)).map(fd =>
        fd.type === 'heading'
          ? <h4 key={fd.key} className="form-heading">{fd.label}{fd.hint && <small>{fd.hint}</small>}</h4>
          : <Field key={fd.key} fd={fd} form={form} onChange={onChange} record={record}
            disabled={disabled || fd.readOnly || (managerOnly(fd, form) && !isManager)} />)}
    </div>
  )
}
