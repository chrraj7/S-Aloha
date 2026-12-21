import React, { useEffect, useState } from 'react'
import { useUnsavedGuard } from '../unsavedGuard'
import { dateTimeFr, calendarFr, numberFr } from '../fields'
import RecordForm, { applies, toForm } from './RecordForm'
import { saveFields } from './RecordActions'
import { confirmAction } from './ConfirmDialog'
import Notice from './Notice'

/**
 * Blocs de la vue de lecture : `config.blocks` ([{ title, fields: [clés] }], les champs non
 * cités vont dans « Autres informations »), sinon les intertitres de la configuration
 * (`type: 'heading'`, dont le `when` vaut pour tout le bloc), sinon un seul bloc.
 */
export function blocksOf(config) {
  const valued = config.fields.filter(fd => fd.type !== 'heading')
  if (config.blocks) {
    const used = new Set(config.blocks.flatMap(b => b.fields))
    const rest = valued.filter(fd => !used.has(fd.key))
    return [
      ...config.blocks.map(b => ({ title: b.title, fields: b.fields.map(k => valued.find(fd => fd.key === k)).filter(Boolean) })),
      ...(rest.length ? [{ title: 'Autres informations', fields: rest }] : []),
    ]
  }
  const blocks = []
  let current = { title: 'Informations', fields: [] }
  for (const fd of config.fields) {
    if (fd.type === 'heading') {
      if (current.fields.length) blocks.push(current)
      current = { title: fd.label, heading: fd, fields: [] }
    } else current.fields.push(fd)
  }
  if (current.fields.length) blocks.push(current)
  return blocks
}

/** Valeur lisible d'un champ ; null s'il n'est pas renseigné. */
export function display(fd, record) {
  const v = record[fd.key]
  if (fd.type === 'person') return record[fd.nameKey] || v || null
  // Une case décochée répète sa question : « Incident majeur : non », pas un « Non » sous « Gravité ».
  if (fd.type === 'checkbox') return v ? (fd.checkboxLabel ?? 'Oui') : fd.checkboxLabel ? `${fd.checkboxLabel} : non` : 'Non'
  if (fd.type === 'checklist') {
    // Les choix cochés, par leur libellé ; une valeur sortie de la liste reste lisible.
    const chosen = (fd.read ? fd.read(record) : v) ?? []
    const options = typeof fd.options === 'function' ? [] : fd.options
    return chosen.length ? chosen.map(x => options.find(o => String(o.value) === String(x))?.label ?? String(x)).join(', ') : null
  }
  if (v === null || v === undefined || v === '') return null
  if (fd.boolean) return v === true || v === 'true' ? 'Oui' : 'Non'
  if (fd.format) return fd.format(v)
  // ORG-11 : une date du calendrier n'est jamais convertie.
  if (fd.type === 'date') return calendarFr(v)
  if (fd.type === 'datetime') return dateTimeFr(v)
  if (fd.type === 'number') return numberFr(v)
  if (fd.type === 'select') {
    if (typeof fd.options === 'function') return String(v)
    const o = fd.options.find(x => (typeof x === 'object' ? String(x.value) === String(v) : x === v))
    return o ? (typeof o === 'object' ? o.label : o) : (fd.keepUnknown?.(v) ?? String(v))
  }
  return String(v)
}

/**
 * Informations d'une fiche en lecture, par blocs, avec « Modifier » par bloc (F15, constats 41
 * et 47). Un seul bloc s'édite à la fois ; quitter un bloc modifié demande confirmation. Seuls
 * les champs qui s'appliquent au statut s'affichent ; les motifs d'une étape viennent avec sa
 * boîte (en-tête d'action). Le titre est celui de la page : il se modifie dans son bloc.
 */
export default function RecordBlocks({ config, record, editable, isManager, onSaved, focus }) {
  const [editing, setEditing] = useState(null)
  const [f, setF] = useState(null)
  const [edited, setEdited] = useState({})
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const base = { ...toForm(config.fields, record), status: record.status }
  const dirty = Object.keys(edited).some(k => edited[k] !== base[k])
  useUnsavedGuard(dirty)
  const start = i => { setEditing(i); setF(base); setEdited({}); setMsg(null) }
  const leave = () => { setEditing(null); setF(null); setEdited({}) }
  const ask = then => (dirty
    ? confirmAction({ title: 'Abandonner les modifications du bloc ?', body: 'Elles ne sont pas enregistrées.', confirmLabel: 'Abandonner', danger: true })
      .then(ok => ok && then())
    : then())
  const change = patch => { setEdited(prev => ({ ...prev, ...patch })); setF(prev => ({ ...prev, ...patch })) }
  // Constat 39 : une action d'encadré recharge la fiche pendant la saisie d'un bloc ; les champs
  // saisis gardent leur valeur, les autres prennent celle de l'enregistrement rechargé.
  useEffect(() => {
    if (editing !== null) setF({ ...toForm(config.fields, record), status: record.status, ...edited })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [record])
  // `focus = { key }` : ouvrir le bloc du champ et y placer le curseur (rubrique manquante d'une déclaration).
  const blocks = blocksOf(config)
  useEffect(() => {
    if (!focus || !editable) return
    const i = blocks.findIndex(b => b.fields.some(fd => fd.key === focus.key))
    if (i < 0) return
    if (editing !== i) ask(() => start(i))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [focus])
  useEffect(() => {
    if (!focus || editing === null) return
    const el = document.querySelector(`[data-field="${focus.key}"]`)
    el?.scrollIntoView?.({ block: 'center' })
    el?.querySelector('input, select, textarea')?.focus()
  }, [focus, editing])
  const save = () => {
    setBusy(true)
    saveFields(config, record, edited, record.status)
      .then(saved => {
        leave()
        setMsg({ ok: true, text: saved.status === record.status ? 'Modifications enregistrées.'
          : `Modifications enregistrées. Statut repassé à « ${saved.status} » : une nouvelle validation d’un gestionnaire est requise.` })
        onSaved()
      })
      .catch(e => setMsg({ ok: false, text: e.message }))
      .finally(() => setBusy(false))
  }

  return (
    <div className="record-blocks">
      <Notice msg={msg} />
      {blocks.map((b, i) => {
        if (b.heading && !applies(b.heading, base, record)) return null
        const fields = b.fields.filter(fd => (!fd.show || fd.show(record)) && !fd.onlyCreate)
        const visible = fields.filter(fd => applies(fd, base, record) && fd.key !== 'title')
        if (editing !== i && visible.length === 0) return null
        const id = `bloc-${i}`
        return (
          <section key={b.title} className="card record-block" aria-labelledby={id}>
            <div className="record-block-head">
              <h2 id={id}>{b.title}</h2>
              {editable && editing !== i && (
                <button type="button" className="btn ghost small" aria-label={`Modifier : ${b.title}`} onClick={() => ask(() => start(i))}>Modifier</button>)}
            </div>
            {b.heading?.hint && <p className="muted small">{typeof b.heading.hint === 'function' ? b.heading.hint(base) : b.heading.hint}</p>}
            {editing === i ? (
              <>
                <RecordForm fields={fields} form={f} onChange={change} isManager={isManager} record={record} />
                <div className="actions">
                  <button type="button" className="btn" onClick={save} disabled={busy || !f.title}>{busy ? 'Enregistrement…' : 'Enregistrer'}</button>
                  <button type="button" className="btn ghost" onClick={() => ask(leave)} disabled={busy}>Annuler</button>
                  {dirty && <span className="muted small" role="status">Modifications non enregistrées.</span>}
                </div>
              </>
            ) : (
              <dl className="record-fields">
                {visible.map(fd => {
                  const v = display(fd, record)
                  return (
                    <div key={fd.key} className={fd.type === 'textarea' || fd.full ? 'full' : undefined}>
                      <dt>{fd.label}</dt>
                      <dd className={fd.type === 'textarea' ? 'is-text' : undefined}>{v ?? <span className="muted">Non renseigné</span>}</dd>
                    </div>)
                })}
              </dl>
            )}
          </section>
        )
      })}
    </div>
  )
}
