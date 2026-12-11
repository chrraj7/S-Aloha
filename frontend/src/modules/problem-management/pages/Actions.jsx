import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import Notice from '../../../core/components/Notice'
import { calendarFr, todayIso } from '../../../core/fields'
import StatusBadge from '../../../core/components/StatusBadge'

/**
 * Suivi transverse des actions correctives. F15, constats 20 et 21 : chaque action mène à sa fiche
 * (le problème, onglet des actions, ancré sur elle) ; le retard s'écrit en toutes lettres.
 */
export default function Actions() {
  const fid = useId()
  const [items, setItems] = useState([])
  const [status, setStatus] = useState('')
  const [mine, setMine] = useState(false)
  const [error, setError] = useState('')
  const me = getUser()?.username

  const load = () => api.actions.all({ ...(status && { status }), ...(mine && { assignee: me }) })
    .then(setItems).catch(e => setError(e.message))
  useEffect(() => { load() }, [status, mine])

  // En retard à partir du LENDEMAIN de l'échéance, comme côté API (M6) :
  // comparer des dates AAAA-MM-JJ, pas un instant à minuit UTC.
  const overdue = a => a.dueDate && !['Terminée', 'Annulée'].includes(a.status)
    && a.dueDate.slice(0, 10) < todayIso()

  return (
    <>
      <h1 className="page-title">Actions correctives</h1>
      <p className="page-sub">Suivi transverse des actions et de leurs affectations RACI.</p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="registry-toolbar">
        <div className="field"><label htmlFor={fid + '-s'}>Statut</label>
          <select id={fid + '-s'} value={status} onChange={e => setStatus(e.target.value)}>
            <option value="">Tous les statuts</option>
            <option>À faire</option><option>En cours</option><option>Terminée</option><option>Annulée</option>
          </select></div>
        <label className="check registry-mine">
          <input type="checkbox" checked={mine} onChange={e => setMine(e.target.checked)} />
          Mes affectations
        </label>
      </div>

      <table className="cards">
        <thead><tr><th>Action</th><th>Problème</th><th>Statut</th><th>Échéance</th><th>RACI</th></tr></thead>
        <tbody>
          {items.map(a => (
            <tr key={a.id}>
              <td data-cell="title"><Link to={`/problems/${a.problem.id}#action-${a.id}`}><b>{a.title}</b></Link></td>
              <td data-cell="wide" data-label="Problème"><Link to={'/problems/' + a.problem.id}>{a.problem.reference}</Link> — {a.problem.title}</td>
              <td data-label="Statut"><StatusBadge status={a.status} /></td>
              <td data-label="Échéance" style={overdue(a) ? { color: 'var(--danger)', fontWeight: 700 } : {}}>
                {calendarFr(a.dueDate)}
                {overdue(a) && <span className="badge t-bad" style={{ marginLeft: 6 }}>en retard</span>}
              </td>
              <td data-cell="wide" data-label="RACI">{a.raci.map(r => (
                <span className="chip" key={r.id}>
                  <span className={'badge ' + r.role}>{r.role}</span>{r.assigneeDisplayName}
                </span>))}
              </td>
            </tr>
          ))}
          {items.length === 0 && <tr><td colSpan={5} style={{ color: 'var(--muted)' }}>Aucune action à afficher.</td></tr>}
        </tbody>
      </table>
    </>
  )
}
