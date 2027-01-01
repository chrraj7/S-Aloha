import React, { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import Tabs, { useTabs } from '../../components/Tabs'
import Loading from '../../components/Loading'
import { confirmAction } from '../../components/ConfirmDialog'

const TABS = [{ id: 'incident', label: 'Incidents' }, { id: 'problem', label: 'Problèmes' }]

/**
 * Une ligne : renommer, (dés)activer, supprimer tant qu'elle n'est pas utilisée (ADM-50, ADM-53). Pendant une demande,
 * ses boutons attendent : un double-clic n'envoie qu'une demande (#1018). La suppression se confirme d'abord.
 */
function Row({ c, onSaved, onError }) {
  const [name, setName] = useState(c.name)
  const [busy, setBusy] = useState(false)
  const run = ask => { setBusy(true); return ask().then(onSaved).catch(e => onError(e.message)).finally(() => setBusy(false)) }
  const save = dto => run(() => api.categories.update(c.id, { practice: c.practice, name: c.name, active: c.active, ...dto }))
  const remove = () => confirmAction({ title: `Supprimer la catégorie « ${c.name} » ?`,
    body: 'Aucun enregistrement ne la porte.', confirmLabel: 'Supprimer', danger: true })
    .then(ok => ok && run(() => api.categories.remove(c.id)))
  return (
    <tr className={c.active ? '' : 'muted'}>
      <td>
        <form className="inline-form" onSubmit={e => { e.preventDefault(); if (!busy && name.trim() && name !== c.name) save({ name }) }}>
          <input value={name} onChange={e => setName(e.target.value)} aria-label={`Nom de la catégorie ${c.name}`} maxLength={100} />
          {name !== c.name && <button className="btn ghost small" disabled={busy}>Renommer</button>}
        </form>
      </td>
      <td>{c.usage}</td>
      <td>{c.active ? 'Active' : 'Désactivée'}</td>
      <td className="actions">
        <button className="btn ghost small" onClick={() => save({ active: !c.active })} disabled={busy}>{c.active ? 'Désactiver' : 'Réactiver'}</button>
        {c.usage === 0 && <button className="btn small danger" onClick={remove} disabled={busy}>Supprimer</button>}
      </td>
    </tr>
  )
}

/**
 * Paramétrage → Catégories (ADM-50 à ADM-53, SOC-27) : la liste des catégories d'incident et de
 * problème. Dès qu'une pratique a une catégorie active, la saisie se fait dans la liste.
 */
export default function Categories() {
  const [params, setParams] = useSearchParams()
  const tabIds = useTabs()
  const tab = TABS.find(t => t.id === params.get('practice')) ?? TABS[0]
  const [list, setList] = useState(null)
  const [name, setName] = useState('')
  const [error, setError] = useState('')
  const [adding, setAdding] = useState(false)
  const load = () => api.categories.list(tab.id).then(l => { setList(l); setError('') }).catch(e => setError(e.message))
  useEffect(() => { setList(null); load() }, [tab.id])
  const add = e => {
    e.preventDefault()
    if (adding) return
    setAdding(true)
    api.categories.create({ practice: tab.id, name }).then(() => { setName(''); load() }).catch(err => setError(err.message))
      .finally(() => setAdding(false))
  }
  const active = list?.filter(c => c.active).length ?? 0

  return (
    <>
      <h1 className="page-title">Catégories</h1>
      <p className="page-sub">
        Les catégories proposées à la saisie des incidents et des problèmes. Une catégorie utilisée ne se supprime pas :
        désactivée, elle reste sur les enregistrements qui la portent mais ne se choisit plus.
      </p>
      <Tabs ids={tabIds} tabs={TABS} current={tab.id} label="Pratique"
        onSelect={id => setParams(id === 'incident' ? {} : { practice: id }, { replace: true })} />
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card" {...tabIds.panel(tab.id)}>
        <p className="muted small">
          {active === 0
            ? 'Aucune catégorie active : la catégorie se saisit librement.'
            : `${active} catégorie(s) active(s) : la catégorie se choisit dans la liste.`}
        </p>
        <form className="inline-form" onSubmit={add}>
          <input value={name} onChange={e => setName(e.target.value)} placeholder="Ex. : Réseau" aria-label="Nouvelle catégorie" maxLength={100} />
          <button className="btn" disabled={!name.trim() || adding}>Ajouter</button>
        </form>
        {!list && !error && <Loading />}
        {list?.length > 0 && (
          <div className="table-scroll">
            <table>
              <thead><tr><th>Catégorie</th><th>Utilisations</th><th>État</th><th></th></tr></thead>
              <tbody>{list.map(c => <Row key={`${c.id}-${c.name}-${c.active}`} c={c} onSaved={load} onError={setError} />)}</tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
