// Réglages › Paramétrage › Continuité, points de préparation (SCM-40) : le référentiel tenu par l'Admin. Les 27 points
// embarqués reprennent la structure du guide de l'ANSSI, sans son texte ; l'organisation rédige ses descriptions,
// ajoute, renomme, désactive des points et dit lesquels sont sensibles.
import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'

const EMPTY = { reference: '', theme: '', title: '', description: '' }

/** La source des points embarqués, nommée partout où ils s'affichent. */
export function PreparationSource({ source }) {
  return (
    <p className="muted small">
      Source des points marqués « Guide de l’ANSSI » : {source.publisher}, <a href={source.url} target="_blank" rel="noreferrer"><i>{source.title}</i></a>,
      collection « {source.collection} », {source.version}, sous {source.licence}. {source.notice}
    </p>
  )
}

export default function PreparationPointsSettings() {
  const [data, setData] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [edit, setEdit] = useState(null)   // { id?, reference, theme, title, description }
  useEffect(() => { api.continuity.preparationPoints().then(setData).catch(e => setMsg({ ok: false, text: e.message })) }, [])
  if (!data) return msg ? <Notice msg={msg} /> : <Loading lines={6} />

  const save = (point, done) => {
    setBusy(true); setMsg(null)
    return api.continuity.savePreparationPoints([point]).then(v => { setData(v); setEdit(null); setMsg({ ok: true, text: done }) })
      .catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }
  const submit = e => {
    e.preventDefault()
    save(edit, edit.id ? 'Point enregistré.' : 'Point ajouté.')
  }
  const field = (key, label, props = {}) => (
    <div className={'field' + (props.full ? ' full' : '')}>
      <label htmlFor={'pp-' + key}>{label}</label>
      {props.area
        ? <textarea id={'pp-' + key} rows="3" maxLength="2000" value={edit[key]} onChange={e => setEdit({ ...edit, [key]: e.target.value })} />
        : <input id={'pp-' + key} required={props.required} maxLength={props.max} value={edit[key]} onChange={e => setEdit({ ...edit, [key]: e.target.value })} />}
      {props.hint && <small className="field-hint">{props.hint}</small>}
    </div>
  )
  return (
    <section className="card" aria-labelledby="pp-titre">
      <h2 className="card-title" id="pp-titre">Points de préparation</h2>
      <p className="muted small">Ce qui se prépare à froid pour reconstruire. Le détail de chaque point se lit dans le guide ; la description est celle de votre organisation.
        Un point désactivé garde ses états. La preuve d’un point sensible ne se publie pas : elle se dit par une mention lue des seuls gestionnaires.</p>
      <Notice msg={msg} />
      <DataTable compact caption="Points de préparation" rows={data.points} rowKey={p => p.id} columns={[
        { h: 'Réf.', v: p => p.reference || '—' },
        { h: 'Thème', v: p => p.theme },
        { h: 'Intitulé', rowHeader: true, v: p => <>{p.title}{p.description && <div className="muted small">{p.description}</div>}</> },
        { h: 'Origine', v: p => <span className={'badge ' + (p.origin === 'Organisation' ? 't-closed' : 't-open')}>{p.origin}</span> },
        { h: 'Sensible', v: p => <input type="checkbox" checked={p.sensitive} disabled={busy} aria-label={`${p.title} : sensible`}
          onChange={e => save({ id: p.id, sensitive: e.target.checked }, e.target.checked ? 'Point dit sensible.' : 'Point dit non sensible.')} /> },
        { h: 'Actif', v: p => <input type="checkbox" checked={p.active} disabled={busy} aria-label={`${p.title} : actif`}
          onChange={e => save({ id: p.id, active: e.target.checked }, e.target.checked ? 'Point réactivé.' : 'Point désactivé : il garde ses états.')} /> },
        { h: 'Action', hidden: true, cell: 'actions', v: p => <button type="button" className="btn ghost small" aria-label={`Modifier ${p.title}`}
          onClick={() => setEdit({ id: p.id, reference: p.reference, theme: p.theme, title: p.title, description: p.description })}>Modifier</button> },
      ]} />
      <PreparationSource source={data.source} />
      {edit ? (
        <form onSubmit={submit} aria-label={edit.id ? 'Modifier le point' : 'Ajouter un point'}>
          <div className="form-grid">
            {field('reference', 'Référence', { max: 20 })}
            {field('theme', 'Thème', { required: true, max: 100 })}
            {field('title', 'Intitulé', { required: true, max: 200, full: true,
              hint: edit.id ? 'Renommé, un point du guide devient un point de votre organisation et ne porte plus la mention de l’ANSSI.' : undefined })}
            {field('description', 'Description', { area: true, full: true, hint: 'Ce que votre organisation prépare pour ce point. Jamais un secret : ni mot de passe ni clé.' })}
          </div>
          <div className="actions">
            <button className="btn" disabled={busy}>{edit.id ? 'Enregistrer le point' : 'Ajouter le point'}</button>
            <button type="button" className="btn ghost" onClick={() => setEdit(null)}>Annuler</button>
          </div>
        </form>
      ) : <div className="actions"><button type="button" className="btn ghost" onClick={() => setEdit(EMPTY)}>Ajouter un point</button></div>}
    </section>
  )
}
