import React, { useId } from 'react'
import DirectoryPicker from './DirectoryPicker'
import { getUser } from '../../api'
import { AssigneeIcon } from './icons'
import { fromZonedInput, toZonedInput, zoneLabel } from '../fields'

/*
 * Formulaire décrit par une liste de champs (configuration des modules) :
 *   { key, label, type, options, required, default, full, create, readOnly, managerOnly, placeholder, rows }
 * `readOnly` : champ figé, toujours ou selon l'enregistrement (fonction `(form, record)` : exercice démarré, SCM-12).
 * type : text (défaut), textarea, select, date, datetime, number, checkbox,
 *        person (utilisateur/groupe AD : clés `key` et `nameKey`, `typeKey` facultatif),
 *        checklist (plusieurs choix parmi `options` [{ value, label }], envoyés en tableau ; `read(record)` : les
 *        valeurs cochées quand l'enregistrement ne les porte pas sous `key` ; `emptyOptions` : phrase sans choix).
 * `create: false` masque le champ dans le formulaire de création, `onlyCreate` hors de
 * la création (donnée de proposition, comme l'enregistrement d'origine) ; `boolean` : liste
 * Oui / Non / non renseigné, envoyée en vrai, faux ou null ; `numeric`
 * envoie la valeur d'une liste comme nombre (identifiant, étape…) ; `managerOnly`
 * fige le champ pour qui n'est ni Manager ni Admin (incident majeur, INC-13) ; en fonction
 * des valeurs saisies, seulement quand elle tient (note d'une amélioration validée, CSI-12).
 * `when(form, record)` n'affiche le champ que si la condition tient (champs du portefeuille pour
 * une application, CFG-43 ; champs d'une étape, selon le statut choisi et celui de
 * l'enregistrement, F15 constat 47) ; `requiredIn` : statuts qui rendent le champ obligatoire ; `hint` : aide sous le champ ; `type: 'heading'` : intertitre d'un
 * bloc de champs (sans valeur), soumis au même `when`. `hint` peut dépendre des valeurs (fonction).
 */

const capitalized = s => s.charAt(0).toUpperCase() + s.slice(1)

/** Champs porteurs d'une valeur (les intertitres n'en ont pas). */
const valued = fields => fields.filter(fd => fd.type !== 'heading')

/** Le champ s'applique-t-il aux valeurs saisies (et à l'enregistrement, sur une fiche) ? */
export const applies = (fd, form, record) => !fd.when || fd.when(form, record)

/** Le champ est-il obligatoire, toujours ou pour le statut choisi (`requiredIn`) ? */
export const isRequired = (fd, form) => !!fd.required || !!fd.requiredIn?.includes(form.status)

/** Champ réservé aux gestionnaires : toujours, ou selon les valeurs saisies. */
const managerOnly = (fd, form) => (typeof fd.managerOnly === 'function' ? fd.managerOnly(form) : !!fd.managerOnly)

/** Aide du champ : texte, ou fonction des valeurs saisies. */
const hintOf = (fd, form) => (typeof fd.hint === 'function' ? fd.hint(form) : fd.hint)

/** Valeurs de formulaire à partir d'un enregistrement de l'API (ou de valeurs par défaut). */
export function toForm(fields, record = {}) {
  const f = {}
  for (const fd of valued(fields)) {
    const v = record[fd.key] ?? fd.default
    if (fd.type === 'checklist') f[fd.key] = (fd.read ? fd.read(record) : record[fd.key]) ?? []
    else if (fd.type === 'date') f[fd.key] = v ? String(v).slice(0, 10) : ''
    // ORG-14 : un champ « date et heure » se lit et se saisit à l'heure de l'organisation, quel que soit le poste.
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

/** Corps de requête à partir des valeurs de formulaire. */
export function toPayload(fields, form) {
  const p = {}
  for (const fd of valued(fields)) {
    const v = form[fd.key]
    // ORG-11 : une date du calendrier part à minuit UTC de sa date (« 2026-12-07 » → 2026-12-07T00:00:00Z).
    if (fd.type === 'checklist') p[fd.key] = (v ?? []).map(x => (fd.numeric ? Number(x) : x))
    else if (fd.type === 'date') p[fd.key] = v ? new Date(v).toISOString() : null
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
          {!disabled && <button type="button" onClick={() => set(null)} title="Retirer" aria-label={`Retirer ${form[fd.nameKey] || id}`}>×</button>}
        </span>
      )}
      {!disabled && <DirectoryPicker id={inputId} onPick={set} placeholder={id ? 'Remplacer…' : 'Rechercher dans l\'annuaire…'} />}
    </>
  )
}

function Field({ fd, form, onChange, disabled, record }) {
  // Constat 46 (audit du 2026-11-30) : le libellé désigne son contrôle, l'obligation et l'aide y sont reliées.
  const id = useId()
  const hint = hintOf(fd, form)
  const required = isRequired(fd, form)
  // ORG-14 : le fuseau de la saisie est dit à côté d'un champ « date et heure ».
  const zoned = fd.type === 'datetime'
  const describedBy = [hint && id + '-aide', zoned && id + '-fuseau'].filter(Boolean).join(' ') || undefined
  const a11y = { id, 'aria-required': required || undefined, 'aria-describedby': describedBy }
  const v = form[fd.key]
  // `options(form, record)` : choix qui dépendent de l'enregistrement (codes de clôture d'un problème selon son statut).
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
    case 'checklist': {
      // Plusieurs choix : un groupe nommé par sa légende, une case par choix.
      const chosen = (v ?? []).map(String)
      const toggle = value => onChange({ [fd.key]: chosen.includes(String(value)) ? (v ?? []).filter(x => String(x) !== String(value)) : [...(v ?? []), value] })
      return (
        <fieldset className="field full checklist" data-field={fd.key} aria-describedby={describedBy}>
          <legend>{fd.label}{required && ' *'}</legend>
          {options.length === 0 && <p className="muted small">{fd.emptyOptions ?? 'Aucun choix possible.'}</p>}
          {options.map(o => (
            <label key={o.value} className="check">
              <input type="checkbox" checked={chosen.includes(String(o.value))} onChange={() => toggle(o.value)} disabled={disabled} /> {o.label}
            </label>))}
          {hint && <small className="field-hint" id={id + '-aide'}>{hint}</small>}
        </fieldset>)
    }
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
 * Grille de champs ; `onChange` reçoit un objet partiel à fusionner dans `form`.
 * `isManager` : rôle de gestionnaire sur le périmètre de l'enregistrement (PER-06), calculé
 * par la fiche ; sans lui, le rôle AD.
 */
export default function RecordForm({ fields, form, onChange, disabled, creating, isManager: managerHere, record }) {
  const isManager = managerHere ?? ['Admin', 'Manager'].includes(getUser()?.role)
  return (
    <div className="form-grid">
      {fields.filter(fd => !(creating && fd.create === false) && !(!creating && fd.onlyCreate) && applies(fd, form, record)).map(fd =>
        fd.type === 'heading'
          ? <h4 key={fd.key} className="form-heading">{fd.label}{fd.hint && <small>{fd.hint}</small>}</h4>
          : <Field key={fd.key} fd={fd} form={form} onChange={onChange} record={record}
            disabled={disabled || (typeof fd.readOnly === 'function' ? fd.readOnly(form, record) : !!fd.readOnly) || (managerOnly(fd, form) && !isManager)} />)}
    </div>
  )
}
