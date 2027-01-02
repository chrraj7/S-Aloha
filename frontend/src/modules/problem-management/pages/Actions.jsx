import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import Notice from '../../../core/components/Notice'
import { calendarFr, todayIso } from '../../../core/fields'
import StatusBadge from '../../../core/components/StatusBadge'
import DataTable from '../../../core/components/DataTable'
import Pager from '../../../core/components/Pager'

/**
 * Suivi transverse des actions correctives. F15, constats 20 et 21 : chaque action mène à sa fiche
 * (le problème, onglet des actions, ancré sur elle) ; le retard s'écrit en toutes lettres. #959 : lu par pages
 * de SIZE, le total venant de l'API.
 */
const SIZE = 50
/**
 * Une action corrective est en retard à partir du LENDEMAIN de son échéance, comme côté API (M6) : on compare des
 * dates AAAA-MM-JJ, pas un instant à minuit UTC. Partagé avec la fiche du problème, qui le dit de la même façon.
 */
export const overdue = a => !!a.dueDate && !['Terminée', 'Annulée'].includes(a.status) && a.dueDate.slice(0, 10) < todayIso()

export default function Actions() {
  const fid = useId()
  const [items, setItems] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState('')
  const [mine, setMine] = useState(false)
  const [error, setError] = useState('')
  const me = getUser()?.username

  const load = () => api.actions.page({ ...(status && { status }), ...(mine && { assignee: me }), page, size: SIZE })
    .then(r => { setItems(r.items); setTotal(r.total) }).catch(e => setError(e.message))
  useEffect(() => { load() }, [status, mine, page])
  // Un filtre changé repart de la première page.
  const filter = set => v => { set(v); setPage(1) }


  return (
    <>
      <h1 className="page-title">Actions correctives</h1>
      <p className="page-sub">Suivi transverse des actions et de leurs affectations RACI.</p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="registry-toolbar">
        <div className="field"><label htmlFor={fid + '-s'}>Statut</label>
          <select id={fid + '-s'} value={status} onChange={e => filter(setStatus)(e.target.value)}>
            <option value="">Tous les statuts</option>
            <option>À faire</option><option>En cours</option><option>Terminée</option><option>Annulée</option>
          </select></div>
        <label className="check registry-mine">
          <input type="checkbox" checked={mine} onChange={e => filter(setMine)(e.target.checked)} />
          Mes affectations
        </label>
      </div>

      <DataTable wrap={false} rows={items} empty="Aucune action à afficher." columns={[
        { h: 'Action', cell: 'title', v: a => <Link to={`/problems/${a.problem.id}#action-${a.id}`}><b>{a.title}</b></Link> },
        { h: 'Problème', cell: 'wide', v: a => <><Link to={'/problems/' + a.problem.id}>{a.problem.reference}</Link> — {a.problem.title}</> },
        { h: 'Statut', v: a => <StatusBadge status={a.status} /> },
        { h: 'Échéance', v: a => <span style={overdue(a) ? { color: 'var(--accent-red)', fontWeight: 700 } : undefined}>
          {calendarFr(a.dueDate)}
          {overdue(a) && <span className="badge t-bad trailing">en retard</span>}</span> },
        { h: 'RACI', cell: 'wide', v: a => a.raci.length > 0 && a.raci.map(r => (
          <span className="chip" key={r.id}>
            <span className={'badge ' + r.role}>{r.role}</span>{r.assigneeDisplayName}
          </span>)) },
      ]} />
      <Pager page={page} size={SIZE} total={total} label="Pages des actions" onPage={setPage} />
    </>
  )
}
