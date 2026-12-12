import React, { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import Tabs, { useTabs } from '../../components/Tabs'
import Loading from '../../components/Loading'

const TABS = [{ id: 'incident', label: 'Incidents' }, { id: 'problem', label: 'Problems' }]

/** Une ligne : renommer, (dés)activer, supprimer tant qu'elle n'est pas utilisée (ADM-50, ADM-53). */
function Row({ c, onSaved, onError }) {
  const [name, setName] = useState(c.name)
  const save = dto => api.categories.update(c.id, { practice: c.practice, name: c.name, active: c.active, ...dto }).then(onSaved).catch(e => onError(e.message))
  const remove = () => api.categories.remove(c.id).then(onSaved).catch(e => onError(e.message))
  return (
    <tr className={c.active ? '' : 'muted'}>
      <td>
        <form className="inline-form" onSubmit={e => { e.preventDefault(); if (name.trim() && name !== c.name) save({ name }) }}>
          <input value={name} onChange={e => setName(e.target.value)} aria-label={`Category name ${c.name}`} maxLength={100} />
          {name !== c.name && <button className="btn ghost small">Rename</button>}
        </form>
      </td>
      <td>{c.usage}</td>
      <td>{c.active ? 'Active' : 'Switched off'}</td>
      <td className="actions">
        <button className="btn ghost small" onClick={() => save({ active: !c.active })}>{c.active ? 'Switch off' : 'Reactivate'}</button>
        {c.usage === 0 && <button className="btn small danger" onClick={remove}>Delete</button>}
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
  const load = () => api.categories.list(tab.id).then(l => { setList(l); setError('') }).catch(e => setError(e.message))
  useEffect(() => { setList(null); load() }, [tab.id])
  const add = e => {
    e.preventDefault()
    api.categories.create({ practice: tab.id, name }).then(() => { setName(''); load() }).catch(err => setError(err.message))
  }
  const active = list?.filter(c => c.active).length ?? 0

  return (
    <>
      <h1 className="page-title">Categories</h1>
      <p className="page-sub">
        The categories proposed when entering incidents and problems. A category in use is not deleted: switched off, it stays on the records that carry it but can no longer be chosen.
      </p>
      <Tabs ids={tabIds} tabs={TABS} current={tab.id} label="Practice"
        onSelect={id => setParams(id === 'incident' ? {} : { practice: id }, { replace: true })} />
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card" {...tabIds.panel(tab.id)}>
        <p className="muted small">
          {active === 0
            ? 'No active category: the category is entered freely.'
            : `${active} active category(ies): the category is chosen from the list.`}
        </p>
        <form className="inline-form" onSubmit={add}>
          <input value={name} onChange={e => setName(e.target.value)} placeholder="E.g.: Network" aria-label="New category" maxLength={100} />
          <button className="btn" disabled={!name.trim()}>Add</button>
        </form>
        {!list && !error && <Loading />}
        {list?.length > 0 && (
          <div className="table-scroll">
            <table>
              <thead><tr><th>Category</th><th>Uses</th><th>State</th><th></th></tr></thead>
              <tbody>{list.map(c => <Row key={`${c.id}-${c.name}-${c.active}`} c={c} onSaved={load} onError={setError} />)}</tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
